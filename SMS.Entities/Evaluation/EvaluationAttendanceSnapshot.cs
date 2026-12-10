using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A period-specific snapshot of an employee's attendance, derived from machine punches
    /// (Tran_MachineRawPunch) minus the holiday/OffDay calendar. EIMS stores presence only
    /// (a punch = present that day), so only working/present/absent days and a percentage are
    /// derivable; late/leave/half-day are not available and are left null. The AttendanceScore is
    /// computed from the configured attendance rules and never overwrites the voting score.
    /// </summary>
    public class EvaluationAttendanceSnapshot : CommonProps
    {
        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EvaluationTargetId { get; set; }
        public EvaluationTarget EvaluationTarget { get; set; }

        public int EmployeeId { get; set; }

        public int WorkingDays { get; set; }
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }

        /// <summary>PresentDays / WorkingDays * 100, decimal to avoid float drift.</summary>
        public decimal AttendancePercent { get; set; }

        /// <summary>Normalised 0..10 attendance score produced by the configured rules.</summary>
        public decimal AttendanceScore { get; set; }

        public DateTime SourceFrom { get; set; }
        public DateTime SourceTo { get; set; }
        public DateTime GeneratedAt { get; set; }

        /// <summary>Set when a later attendance correction means this snapshot/result must be reviewed.</summary>
        public bool NeedsRecalc { get; set; }
    }
}
