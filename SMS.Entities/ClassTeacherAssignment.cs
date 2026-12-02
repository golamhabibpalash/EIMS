using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities
{
    /// <summary>
    /// One period during which a teacher is the class teacher of a class (AcademicSectionId null)
    /// or of one section. Rows are history: a replacement, removal or permission change closes the
    /// current row (EndDate set) and, where needed, opens a new one. A row is never deleted.
    /// At most one row per class / section is current (EndDate null).
    /// </summary>
    public class ClassTeacherAssignment : CommonProps
    {
        [Display(Name = "Class")]
        public int AcademicClassId { get; set; }
        public AcademicClass AcademicClass { get; set; }

        /// <summary>Null = the whole class (it is not split into sections for this assignment).</summary>
        [Display(Name = "Section")]
        public int? AcademicSectionId { get; set; }
        public AcademicSection AcademicSection { get; set; }

        [Display(Name = "Class Teacher")]
        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }

        /// <summary>On: may take and change attendance for the class / section. Off: view only.</summary>
        [Display(Name = "Attendance management")]
        public bool CanManageAttendance { get; set; }

        /// <summary>First day of the period (institute date).</summary>
        [Display(Name = "From")]
        public DateTime StartDate { get; set; }

        /// <summary>Last day of the period; null while the assignment is current.</summary>
        [Display(Name = "To")]
        public DateTime? EndDate { get; set; }

        /// <summary>Why the period ended: see <see cref="ClassTeacherEndReasons"/>.</summary>
        [StringLength(20)]
        public string EndReason { get; set; }

        [StringLength(450)]
        public string EndedBy { get; set; }

        [StringLength(500)]
        public string Note { get; set; }
    }

    public static class ClassTeacherEndReasons
    {
        public const string Replaced = "Replaced";
        public const string Removed = "Removed";
        public const string PermissionChanged = "Permission";
    }
}
