using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A frozen list of who was eligible to vote in a period, captured when the period opens so that
    /// a student/employee later going inactive does not retroactively change who "could" have voted.
    /// This records eligibility only; it is never joined to ballots.
    /// </summary>
    public class EvaluationEligibleVoter
    {
        public int Id { get; set; }

        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationVoterType"/>.</summary>
        public int VoterType { get; set; }

        /// <summary>Student.Id for students, Employee.Id for teacher/employee voters.</summary>
        public int VoterReferenceId { get; set; }

        /// <summary>Snapshot display name for authority participation stats (not linked to ballots).</summary>
        public string DisplayName { get; set; }

        public bool IsEligible { get; set; } = true;

        public DateTime SnapshotAt { get; set; }
    }
}
