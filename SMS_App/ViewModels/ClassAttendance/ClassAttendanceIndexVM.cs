using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;

namespace SMS_App.ViewModels.ClassAttendance;

/// <summary>The class / section attendance page. The day is always today (institute time).</summary>
public class ClassAttendanceIndexVM
{
    /// <summary>yyyy-MM-dd, sent back with every save so a page left open past midnight is refused.</summary>
    public string Today { get; set; }
    public string TodayDisplay { get; set; }
    /// <summary>HH:mm, the default time for a student marked present.</summary>
    public string Now { get; set; }
    public int? ClassId { get; set; }
    public int? SectionId { get; set; }
    public IEnumerable<SelectListItem> Classes { get; set; } = new List<SelectListItem>();

    /// <summary>School-wide attendance permission (every class, every section).</summary>
    public bool FullAccess { get; set; }
}
