using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Managers;
using SMS.BLL.Managers.Holidays;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using Xunit;

namespace SMS.Tests.Holidays
{
    /// <summary>Year holiday planner: whole-year marking saved as holiday records, never twice.</summary>
    public class HolidayPlannerTests
    {
        private const int Weekly = 1, Govt = 2;
        private readonly ApplicationDbContext _db;
        private readonly OffDayManager _manager;
        private static readonly ISet<int> Types = new HashSet<int> { Weekly, Govt };

        public HolidayPlannerTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking).Options);
            _manager = new OffDayManager(new OffDayRepository(_db));
        }

        private static HolidayPlanItem Item(string date, string name = "Weekly Holiday", int type = Weekly) =>
            new() { Date = date, Name = name, TypeId = type };

        private Task<HolidayPlanResult> Save(int year, params HolidayPlanItem[] items) =>
            _manager.SaveYearPlanAsync(new HolidayPlanRequest { Year = year, Items = items.ToList() }, Types, "admin");

        [Fact]
        public async Task Every_friday_of_a_year_becomes_a_holiday()
        {
            var fridays = Enumerable.Range(0, 365).Select(i => new DateTime(2027, 1, 1).AddDays(i))
                .Where(d => d.Year == 2027 && d.DayOfWeek == DayOfWeek.Friday)
                .Select(d => Item(d.ToString("yyyy-MM-dd"))).ToArray();

            var result = await Save(2027, fridays);

            Assert.True(result.Succeeded);
            Assert.Equal(fridays.Length, result.DaysAdded);
            Assert.Equal(fridays.Length, await _db.OffDays.CountAsync());
            Assert.All(_db.OffDays, h => Assert.Equal(1, h.TotalDays));
        }

        [Fact]
        public async Task Consecutive_days_with_the_same_name_and_type_share_one_record()
        {
            // Friday + Saturday weekly off, then a 3-day Eid, then a lone public holiday.
            var result = await Save(2027,
                Item("2027-01-01"), Item("2027-01-02"),
                Item("2027-03-10", "Eid-ul-Fitr", Govt), Item("2027-03-11", "Eid-ul-Fitr", Govt), Item("2027-03-12", "Eid-ul-Fitr", Govt),
                Item("2027-12-16", "Victory Day", Govt));

            Assert.Equal(3, result.HolidaysAdded);
            Assert.Equal(6, result.DaysAdded);
            var eid = await _db.OffDays.SingleAsync(h => h.OffDayName == "Eid-ul-Fitr");
            Assert.Equal(new DateTime(2027, 3, 10), eid.OffDayStartingDate);
            Assert.Equal(new DateTime(2027, 3, 12), eid.OffDayEndDate);
            Assert.Equal(3, eid.TotalDays);
            Assert.Equal(Govt, eid.OffDayTypeId);
        }

        [Fact]
        public async Task Days_that_are_already_holidays_are_not_added_again()
        {
            _db.OffDays.Add(new OffDay { OffDayName = "Winter break", OffDayTypeId = Govt, OffDayStartingDate = new DateTime(2027, 1, 1), OffDayEndDate = new DateTime(2027, 1, 3), TotalDays = 3 });
            await _db.SaveChangesAsync();

            var first = await Save(2027, Item("2027-01-02"), Item("2027-01-08"));
            var again = await Save(2027, Item("2027-01-08"));

            Assert.Equal(1, first.DaysAdded);
            Assert.Equal(1, first.DaysSkipped);
            Assert.True(again.Succeeded);
            Assert.Equal(0, again.DaysAdded);
            Assert.Equal(2, await _db.OffDays.CountAsync());
        }

        [Theory]
        [InlineData("2026-12-31", "Weekly Holiday", Weekly)]   // other year
        [InlineData("2027-02-30", "Weekly Holiday", Weekly)]   // not a date
        [InlineData("2027-01-08", "  ", Weekly)]               // no name
        [InlineData("2027-01-08", "Weekly Holiday", 99)]       // unknown type
        public async Task Invalid_days_are_refused_and_nothing_is_saved(string date, string name, int type)
        {
            var result = await Save(2027, Item("2027-01-01"), Item(date, name, type));

            Assert.False(result.Succeeded);
            Assert.Empty(_db.OffDays);
        }

        [Fact]
        public void A_holiday_range_covers_each_of_its_days()
        {
            var days = HolidayPlanRules.CoveredDays(new[]
            {
                new OffDay { OffDayStartingDate = new DateTime(2027, 4, 13), OffDayEndDate = new DateTime(2027, 4, 15) },
                new OffDay { OffDayStartingDate = new DateTime(2027, 5, 1), OffDayEndDate = DateTime.MinValue }   // no end date: one day
            });

            Assert.Equal(4, days.Count);
            Assert.Contains(new DateTime(2027, 4, 14), days);
            Assert.Contains(new DateTime(2027, 5, 1), days);
        }

        [Fact]
        public void The_public_holiday_list_gives_fixed_dates_and_leaves_moon_dates_open()
        {
            var victory = BangladeshPublicHolidays.All.Single(p => p.Name == "Victory Day");
            var eid = BangladeshPublicHolidays.All.Single(p => p.Name == "Eid-ul-Fitr");

            Assert.Equal(new DateTime(2027, 12, 16), BangladeshPublicHolidays.DateIn(victory, 2027));
            Assert.Null(BangladeshPublicHolidays.DateIn(eid, 2027));
            Assert.Equal(3, eid.Days);
        }
    }
}
