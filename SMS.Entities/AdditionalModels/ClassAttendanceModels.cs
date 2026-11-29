using System;
using System.Collections.Generic;

namespace SMS.Entities.AdditionalModels
{
    /// <summary>Where a student's attendance for the day comes from.</summary>
    public enum AttendanceSource
    {
        /// <summary>No punch today: the student is absent.</summary>
        None = 0,
        /// <summary>Punched on an attendance machine (ISManual 'N'). Read-only on the class screen.</summary>
        Machine = 1,
        /// <summary>Recorded by staff (ISManual 'Y').</summary>
        Manual = 2,
    }

    /// <summary>The few student columns the class attendance screen needs.</summary>
    public class ClassAttendanceStudent
    {
        public int StudentId { get; set; }
        public string Name { get; set; }
        public string NameBangla { get; set; }
        public int ClassRoll { get; set; }
        public string UniqueId { get; set; }
        public string MachineUserId { get; set; }
        public string Photo { get; set; }
        public string ClassName { get; set; }
        public int? SectionId { get; set; }
        public string SectionName { get; set; }
    }

    /// <summary>One punch of the day, without the columns the screen does not need.</summary>
    public class AttendancePunchInfo
    {
        public int Id { get; set; }
        public string CardNo { get; set; }
        public DateTime PunchDatetime { get; set; }
        public bool IsManual { get; set; }
    }

    /// <summary>A student and today's attendance, as shown on the class attendance screen.</summary>
    public class ClassAttendanceRow
    {
        public ClassAttendanceStudent Student { get; set; }
        public AttendanceSource Source { get; set; }
        /// <summary>First punch of the day (the machine's when there is one), else null.</summary>
        public DateTime? PunchTime { get; set; }
        public bool IsPresent => Source != AttendanceSource.None;
    }

    /// <summary>One student's new attendance, as submitted from the class screen.</summary>
    public class ManualAttendanceChange
    {
        public int StudentId { get; set; }
        public bool Present { get; set; }
        /// <summary>"HH:mm" for a present student; empty means the current time.</summary>
        public string Time { get; set; }
    }

    /// <summary>
    /// A class screen submission. <see cref="Date"/> is the day the page was loaded for
    /// (yyyy-MM-dd); it must still be today when the request arrives.
    /// </summary>
    public class ManualAttendanceRequest
    {
        public int ClassId { get; set; }
        public int? SectionId { get; set; }
        public string Date { get; set; }
        public List<ManualAttendanceChange> Changes { get; set; } = new();
    }

    public class ManualAttendanceResult
    {
        public bool Succeeded { get; set; }
        public string Error { get; set; }
        /// <summary>The student the error is about, so the page can highlight the row.</summary>
        public int? ErrorStudentId { get; set; }
        public int MarkedPresent { get; set; }
        public int TimeUpdated { get; set; }
        public int MarkedAbsent { get; set; }
        /// <summary>Students punched on a machine meanwhile: left exactly as the machine recorded them.</summary>
        public int SkippedMachine { get; set; }
        public int Unchanged { get; set; }

        public static ManualAttendanceResult Fail(string error, int? studentId = null) => new() { Succeeded = false, Error = error, ErrorStudentId = studentId };
    }
}
