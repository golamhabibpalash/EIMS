using System.Collections.Generic;

namespace SMS_App.Areas.API.Models;

// Lean projections for the mobile class-attendance screen. The business rules,
// scope and the day lock all live server-side in IClassAttendanceManager and
// IClassTeacherAccess; these DTOs only carry what the app draws.

/// <summary>The classes (and sections) the signed-in user may take attendance for.</summary>
public class MyAttendanceClassesDto
{
    /// <summary>True for staff with the school-wide "Create Attendance" permission.</summary>
    public bool FullAccess { get; set; }
    public string Today { get; set; }        // yyyy-MM-dd (institute clock)
    public string TodayDisplay { get; set; } // e.g. "Monday, 08 December 2025"
    public string Now { get; set; }          // HH:mm
    public List<AttendanceClassDto> Classes { get; set; } = new();
}

public class AttendanceClassDto
{
    public int Id { get; set; }
    public string Name { get; set; }

    /// <summary>The user may take the whole class in one go (not only a single section).</summary>
    public bool WholeClass { get; set; }

    /// <summary>Sections the user may open; empty when the class has no sections.</summary>
    public List<AttendanceSectionDto> Sections { get; set; } = new();
}

public class AttendanceSectionDto
{
    public int Id { get; set; }
    public string Name { get; set; }
}

/// <summary>A class/section roster with the day's attendance, as the screen shows it.</summary>
public class ClassAttendanceRosterDto
{
    public int ClassId { get; set; }
    public int? SectionId { get; set; }
    public string Date { get; set; }   // the day this roster is for (yyyy-MM-dd)
    public string Today { get; set; }  // institute "today" (yyyy-MM-dd)
    public string Now { get; set; }    // HH:mm

    /// <summary>True only when the day is today AND the user may change this class/section.</summary>
    public bool CanManage { get; set; }

    public List<ClassAttendanceStudentDto> Students { get; set; } = new();
}

public class ClassAttendanceStudentDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string NameBangla { get; set; }
    public int Roll { get; set; }
    public string UniqueId { get; set; }
    public string ClassName { get; set; }
    public string SectionName { get; set; }

    /// <summary>Relative path; the client prefixes the instance base URL.</summary>
    public string PhotoUrl { get; set; }

    /// <summary>"machine" | "manual" | "none".</summary>
    public string Source { get; set; }
    public bool IsPresent { get; set; }

    /// <summary>First punch of the day as "HH:mm", else null.</summary>
    public string Time { get; set; }
    public string TimeDisplay { get; set; } // "hh:mm tt"

    /// <summary>A machine punch is read-only: the app must not let it be changed.</summary>
    public bool Locked { get; set; }
}

/// <summary>The outcome of a save, with the refreshed roster so the app re-renders from the server.</summary>
public class ClassAttendanceSaveResultDto
{
    public bool Succeeded { get; set; }
    public string Message { get; set; }

    /// <summary>Set on a per-student validation failure, so the app can highlight the row.</summary>
    public int? ErrorStudentId { get; set; }

    public int MarkedPresent { get; set; }
    public int TimeUpdated { get; set; }
    public int MarkedAbsent { get; set; }
    public int SkippedMachine { get; set; }

    public ClassAttendanceRosterDto Attendance { get; set; }
}
