using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Records THAT a voter cast a ballot for a target in a period — the "who has voted" list used to
    /// enforce one-vote-per-target and to drive the voter's completed/pending UI. It holds NO scores.
    /// Its counterpart <see cref="EvaluationBallot"/> holds the scores but NO voter reference, and the
    /// two are never joined (there is deliberately no shared token or foreign key between them). A
    /// unique index on (period, target, voter) is what actually prevents a duplicate submission.
    ///
    /// Residual risk, as documented in the security notes: a party with raw database access could
    /// still attempt to correlate a ledger row and a ballot row by their submission timestamps. The
    /// application never does, and timestamps are stored at second resolution to blunt this.
    /// </summary>
    public class EvaluationBallotLedger
    {
        public int Id { get; set; }

        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EvaluationTargetId { get; set; }
        public EvaluationTarget EvaluationTarget { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationVoterType"/>.</summary>
        public int VoterType { get; set; }

        /// <summary>Student.Id for students, Employee.Id for teacher/employee voters.</summary>
        public int VoterReferenceId { get; set; }

        public DateTime SubmittedAt { get; set; }
    }
}
