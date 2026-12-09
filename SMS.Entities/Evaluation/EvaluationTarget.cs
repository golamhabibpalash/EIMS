using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A frozen evaluated-member entry for a period. Employee name / designation / employee-type are
    /// snapshotted so historical results and publications keep the identity the target had at the
    /// time, even if the employee is later renamed, re-designated or deactivated. Ballots and the
    /// ledger reference this row's Id, not Employee directly.
    /// </summary>
    public class EvaluationTarget
    {
        public int Id { get; set; }

        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationTargetType"/>.</summary>
        public int TargetType { get; set; }

        public string EmployeeNameSnapshot { get; set; }
        public string EmployeeNameBanglaSnapshot { get; set; }
        public string DesignationSnapshot { get; set; }
        public string EmployeeTypeSnapshot { get; set; }
        public string PhotoSnapshot { get; set; }
        public bool IsActiveSnapshot { get; set; }

        public DateTime SnapshotAt { get; set; }
    }
}
