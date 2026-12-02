using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SMS.BLL.Managers.Holidays
{
    /// <summary>
    /// Pure rules of the year holiday planner: which days are already holidays, and how chosen
    /// days become OffDay records (consecutive days with the same name and type share one record,
    /// e.g. Friday + Saturday weekly off days become a two-day holiday).
    /// </summary>
    public static class HolidayPlanRules
    {
        public const int MaxNameLength = 150;

        /// <summary>Every calendar day covered by the given holidays.</summary>
        public static HashSet<DateTime> CoveredDays(IEnumerable<OffDay> holidays)
        {
            var days = new HashSet<DateTime>();
            foreach (var h in holidays)
            {
                var end = h.OffDayEndDate.Date < h.OffDayStartingDate.Date ? h.OffDayStartingDate.Date : h.OffDayEndDate.Date;
                for (var d = h.OffDayStartingDate.Date; d <= end; d = d.AddDays(1))
                    days.Add(d);
            }
            return days;
        }

        /// <summary>One run of consecutive days with the same name and type.</summary>
        public sealed record Range(DateTime Start, DateTime End, string Name, int TypeId)
        {
            public int Days => (End - Start).Days + 1;
        }

        public static List<Range> Group(IEnumerable<(DateTime Date, string Name, int TypeId)> days)
        {
            var ranges = new List<Range>();
            foreach (var day in days.OrderBy(d => d.Date))
            {
                var last = ranges.Count > 0 ? ranges[^1] : null;
                if (last != null && last.End.AddDays(1) == day.Date && last.Name == day.Name && last.TypeId == day.TypeId)
                    ranges[^1] = last with { End = day.Date };
                else
                    ranges.Add(new Range(day.Date, day.Date, day.Name, day.TypeId));
            }
            return ranges;
        }
    }
}
