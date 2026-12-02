using BLL.Managers.Base;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SMS.BLL.Managers.Holidays;
using SMS.Entities.AdditionalModels;
using System.Threading.Tasks;

namespace SMS.BLL.Managers;

public class OffDayManager:Manager<OffDay>,IOffDayManager
{
    private readonly IOffDayRepository _offDayRepository;
    public OffDayManager(IOffDayRepository offDayRepository):base(offDayRepository)
    {
        _offDayRepository = offDayRepository;
    }

    public async Task<List<DateTime>> GetMonthlyHolidaysAsync(string monthYear)
    {
        List<DateTime> dateTimes = new List<DateTime>();
        dateTimes = await _offDayRepository.GetMonthlyHolidaysAsync(monthYear);
        return dateTimes;
    }

    public async Task<List<OffDay>> GetYearlyHolidaysAsync(int Year)
    {
        List<OffDay> dateTimes = new List<OffDay>();
        dateTimes = await _offDayRepository.Table.AsNoTracking().Where(s => s.OffDayStartingDate.Year ==Year).ToListAsync();
        return dateTimes;
    }


    public Task<List<OffDay>> GetHolidaysTouchingYearAsync(int year)
    {
        var start = new DateTime(year, 1, 1);
        var end = new DateTime(year, 12, 31);
        return _offDayRepository.Table.AsNoTracking()
            .Where(h => h.OffDayStartingDate <= end && (h.OffDayEndDate >= start || h.OffDayStartingDate >= start))
            .OrderBy(h => h.OffDayStartingDate)
            .ToListAsync();
    }

    public async Task<HolidayPlanResult> SaveYearPlanAsync(HolidayPlanRequest request, ISet<int> validTypeIds, string userId)
    {
        if (request == null || request.Year < 2000 || request.Year > 2100)
            return HolidayPlanResult.Fail("Choose a valid year.");
        var items = request.Items ?? new List<HolidayPlanItem>();
        if (items.Count == 0)
            return HolidayPlanResult.Fail("No days are marked. Mark some days first.");
        if (items.Count > 400)
            return HolidayPlanResult.Fail("Too many days in one save.");

        var chosen = new Dictionary<DateTime, (string Name, int TypeId)>();
        foreach (var item in items)
        {
            if (!DateTime.TryParseExact(item.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) || day.Year != request.Year)
                return HolidayPlanResult.Fail("Every day must be a valid date in the chosen year.");
            var name = item.Name?.Trim();
            if (string.IsNullOrEmpty(name))
                return HolidayPlanResult.Fail("Every holiday needs a name.");
            if (name.Length > HolidayPlanRules.MaxNameLength)
                return HolidayPlanResult.Fail("Keep holiday names under 150 characters.");
            if (!validTypeIds.Contains(item.TypeId))
                return HolidayPlanResult.Fail("Choose a holiday type for every holiday.");
            chosen.TryAdd(day.Date, (name, item.TypeId));   // the same day twice: the first one wins
        }

        var alreadyHoliday = HolidayPlanRules.CoveredDays(await GetHolidaysTouchingYearAsync(request.Year));
        var newDays = chosen.Where(c => !alreadyHoliday.Contains(c.Key)).Select(c => (c.Key, c.Value.Name, c.Value.TypeId)).ToList();
        var result = new HolidayPlanResult { Succeeded = true, DaysSkipped = chosen.Count - newDays.Count };
        if (newDays.Count == 0)
            return result;

        var now = DateTime.Now;
        var ranges = HolidayPlanRules.Group(newDays);
        foreach (var r in ranges)
        {
            _offDayRepository.AddWithoutSave(new OffDay
            {
                OffDayName = r.Name,
                OffDayTypeId = r.TypeId,
                OffDayStartingDate = r.Start,
                OffDayEndDate = r.End,
                TotalDays = r.Days,
                CreatedAt = now, CreatedBy = userId,
                EditedAt = now, EditedBy = userId
            });
        }
        // One SaveChanges: all or nothing.
        if (!await _offDayRepository.SaveAfterAddAsync())
            return HolidayPlanResult.Fail("The holidays could not be saved. Please try again.");

        result.HolidaysAdded = ranges.Count;
        result.DaysAdded = newDays.Count;
        return result;
    }
}
