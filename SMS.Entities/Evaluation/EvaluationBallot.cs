using System;
using System.Collections.Generic;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// An anonymous ballot: the scores a voter gave one target in one period. It intentionally
    /// carries NO voter identity and NO link back to <see cref="EvaluationBallotLedger"/>. The only
    /// voter-derived attribute is <see cref="VoterGroup"/>, a coarse bucket (student / teacher /
    /// employee) required for voter-group-weighted scoring; it cannot identify an individual.
    ///
    /// Do NOT add CreatedBy / a voter FK / a shared ledger token to this type — that would make the
    /// vote attributable and defeat the anonymity guarantee.
    /// </summary>
    public class EvaluationBallot
    {
        public int Id { get; set; }

        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EvaluationTargetId { get; set; }
        public EvaluationTarget EvaluationTarget { get; set; }

        /// <summary>Coarse voter bucket for group weighting — <see cref="SMS.Entities.Enums.EvaluationVoterType"/>.</summary>
        public int VoterGroup { get; set; }

        public DateTime SubmittedAt { get; set; }

        public ICollection<EvaluationBallotScore> Scores { get; set; }
    }
}
