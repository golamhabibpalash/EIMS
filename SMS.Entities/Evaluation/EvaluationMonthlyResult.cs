using System;
using System.Collections.Generic;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// The calculated outcome for one target in one monthly period. VotingScore is the pure voting
    /// result and is never overwritten; CombinedScore (when enabled) is a separate blend of voting,
    /// attendance and management components. Produced by the scoring engine; cleared and recomputed
    /// on recalculation.
    /// </summary>
    public class EvaluationMonthlyResult
    {
        public int Id { get; set; }

        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EvaluationTargetId { get; set; }
        public EvaluationTarget EvaluationTarget { get; set; }

        /// <summary>Final voting score on the criterion scale (decimal, never float).</summary>
        public decimal VotingScore { get; set; }

        public decimal? AttendanceScore { get; set; }
        public decimal? ManagementScore { get; set; }

        /// <summary>Blended performance score when combined scoring is on; null otherwise.</summary>
        public decimal? CombinedScore { get; set; }

        public int ValidBallotCount { get; set; }
        public int StudentBallotCount { get; set; }
        public int TeacherBallotCount { get; set; }
        public int EmployeeBallotCount { get; set; }

        /// <summary>False when below the period's minimum participation threshold (excluded from ranking).</summary>
        public bool MeetsParticipationThreshold { get; set; }

        /// <summary>Rank among qualifying targets of the same target type; null if not ranked.</summary>
        public int? Rank { get; set; }

        public DateTime CalculatedAt { get; set; }

        public ICollection<EvaluationMonthlyCriterionScore> CriterionScores { get; set; }
    }
}
