using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.AdditionalModels;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.ClassTeachers;

/// <summary>Admin > Academic > Class Teachers: every class with its sections and current teacher.</summary>
public class ClassTeacherBoardVM
{
    public bool CanManage { get; set; }
    public List<ClassGroup> Classes { get; set; } = new();

    public class ClassGroup
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; }
        public List<Row> Rows { get; set; } = new();
    }

    public class Row
    {
        public int ClassId { get; set; }
        /// <summary>Null = the whole class.</summary>
        public int? SectionId { get; set; }
        public string SectionName { get; set; }
        public ClassTeacherAssignmentInfo Current { get; set; }
        /// <summary>Why this row cannot get a teacher right now (whole class vs sections), else null.</summary>
        public string BlockedReason { get; set; }
    }
}

public class ClassTeacherAssignVM
{
    public int ClassId { get; set; }
    public int? SectionId { get; set; }
    public string ClassName { get; set; }
    public string SectionName { get; set; }
    public ClassTeacherAssignmentInfo Current { get; set; }
    public string BlockedReason { get; set; }

    [Display(Name = "Class Teacher")]
    public int EmployeeId { get; set; }

    [Display(Name = "Attendance management")]
    public bool CanManageAttendance { get; set; } = true;

    [StringLength(500)]
    [Display(Name = "Note")]
    public string Note { get; set; }

    public List<SelectListItem> Teachers { get; set; } = new();
}

public class ClassTeacherHistoryVM
{
    public int? ClassId { get; set; }
    public int? SectionId { get; set; }
    public int? EmployeeId { get; set; }
    public List<SelectListItem> Classes { get; set; } = new();
    public List<SelectListItem> Sections { get; set; } = new();
    public List<SelectListItem> Teachers { get; set; } = new();
    public List<ClassTeacherAssignmentInfo> Periods { get; set; } = new();
    /// <summary>User id -> user name, for "assigned by" / "ended by".</summary>
    public Dictionary<string, string> UserNames { get; set; } = new();
}
