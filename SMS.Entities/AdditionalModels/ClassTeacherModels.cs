using System;

namespace SMS.Entities.AdditionalModels
{
    /// <summary>A class teacher period with the names the screens show.</summary>
    public class ClassTeacherAssignmentInfo
    {
        public int Id { get; set; }
        public int ClassId { get; set; }
        public string ClassName { get; set; }
        public int ClassSerial { get; set; }
        public int? SectionId { get; set; }
        public string SectionName { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; }
        public string Designation { get; set; }
        public bool CanManageAttendance { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string EndReason { get; set; }
        public string Note { get; set; }
        public string CreatedBy { get; set; }
        public string EndedBy { get; set; }
        public bool IsCurrent => EndDate == null;
    }

    /// <summary>Assign (or replace, or change the attendance permission of) a class / section teacher.</summary>
    public class ClassTeacherAssignRequest
    {
        public int ClassId { get; set; }
        /// <summary>Null = the whole class.</summary>
        public int? SectionId { get; set; }
        public int EmployeeId { get; set; }
        public bool CanManageAttendance { get; set; }
        public string Note { get; set; }
    }

    public class ClassTeacherResult
    {
        public bool Succeeded { get; set; }
        public string Error { get; set; }
        /// <summary>Set on success: what happened, e.g. "Assigned", "Replaced", "PermissionChanged", "Removed".</summary>
        public string Outcome { get; set; }

        public static ClassTeacherResult Fail(string error) => new() { Error = error };
        public static ClassTeacherResult Ok(string outcome) => new() { Succeeded = true, Outcome = outcome };
    }
}
