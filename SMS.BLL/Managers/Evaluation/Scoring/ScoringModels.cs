using System.Collections.Generic;

namespace SMS.BLL.Managers.Evaluation.Scoring
{
    /// <summary>A period criterion as the engine needs it (id, weight, required flag).</summary>
    public class ScoringCriterion
    {
        public int PeriodCriterionId { get; set; }
        public decimal WeightPercent { get; set; }
        public bool IsRequired { get; set; }
    }

    public class ScoringGroupWeight
    {
        public int VoterGroup { get; set; } // EvaluationVoterType value
        public decimal WeightPercent { get; set; }
    }

    /// <summary>Everything the pure engine needs to compute one period's monthly results.</summary>
    public class ScoringRequest
    {
        public IReadOnlyList<SMS.Entities.Evaluation.EvaluationScoreRow> Scores { get; set; }
        public IReadOnlyList<ScoringCriterion> Criteria { get; set; }
        public bool WeightedScoring { get; set; }

        /// <summary>EvaluationScoringPolicy value: 1 equal-individual, 2 voter-group-weighted.</summary>
        public int ScoringPolicy { get; set; }
        public IReadOnlyList<ScoringGroupWeight> GroupWeights { get; set; }

        public int MinParticipationThreshold { get; set; }

        /// <summary>targetId -> EvaluationTargetType value (ranking is within a target type).</summary>
        public IReadOnlyDictionary<int, int> TargetTypes { get; set; }

        /// <summary>EvaluationTieBreakPolicy value.</summary>
        public int TieBreakPolicy { get; set; }

        /// <summary>All target ids in the period, so targets with zero ballots still get a (non-qualifying) row.</summary>
        public IReadOnlyCollection<int> AllTargetIds { get; set; }
    }

    public class ScoredCriterion
    {
        public int PeriodCriterionId { get; set; }
        public decimal Average { get; set; }
        public decimal WeightPercent { get; set; }
        public int BallotCount { get; set; }
    }

    public class ScoredTarget
    {
        public int TargetId { get; set; }
        public decimal VotingScore { get; set; }
        public int ValidBallotCount { get; set; }
        public int StudentBallotCount { get; set; }
        public int TeacherBallotCount { get; set; }
        public int EmployeeBallotCount { get; set; }
        public bool MeetsParticipationThreshold { get; set; }
        public int? Rank { get; set; }
        public List<ScoredCriterion> Criteria { get; set; } = new List<ScoredCriterion>();
    }
}
