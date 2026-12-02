using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace SMS_App.ViewModels.Holidays;

/// <summary>The year holiday planner page.</summary>
public class HolidayYearPlannerVM
{
    public int Year { get; set; }
    public List<SelectListItem> Types { get; set; } = new();
    /// <summary>Days of the year that are already holidays (shown, never added twice).</summary>
    public List<ExistingDay> Existing { get; set; } = new();
    public List<PublicHoliday> PublicHolidays { get; set; } = new();

    public class ExistingDay
    {
        public string Date { get; set; }
        public string Name { get; set; }
    }

    public class PublicHoliday
    {
        public string Name { get; set; }
        public string NameBangla { get; set; }
        /// <summary>yyyy-MM-dd, or null when the date moves with the moon and must be entered.</summary>
        public string Date { get; set; }
        public int Days { get; set; }
    }
}
