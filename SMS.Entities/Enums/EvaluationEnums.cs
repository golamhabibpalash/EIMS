using System;

namespace SMS.Entities.Enums
{
    /// <summary>
    /// Lifecycle of an evaluation period. The numeric values are persisted, so never renumber
    /// them; only append. Valid transitions are enforced in EvaluationPeriodRules, not here.
    /// </summary>
    public enum EvaluationPeriodStatus
    {
        Draft = 1,
        Scheduled = 2,
        Open = 3,
        Closed = 4,
        Processing = 5,
        Calculated = 6,
        Approved = 7,
        Published = 8,
        Cancelled = 9
    }

    /// <summary>
    /// Who may cast a ballot. Students come from the Student table; Teacher / Employee both come
    /// from the Employee table (Teacher = an employee who also holds the Teacher login role).
    /// A ballot stores only this coarse bucket, never the voter's identity.
    /// </summary>
    public enum EvaluationVoterType
    {
        Student = 1,
        Teacher = 2,
        Employee = 3
    }

    /// <summary>Who may be evaluated. Both map to an Employee row.</summary>
    public enum EvaluationTargetType
    {
        Teacher = 1,
        Employee = 2
    }

    /// <summary>How individual ballots are combined into a voting score.</summary>
    public enum EvaluationScoringPolicy
    {
        /// <summary>Every valid ballot counts the same.</summary>
        EqualIndividual = 1,

        /// <summary>Each voter group's average is weighted by a configured percentage.</summary>
        VoterGroupWeighted = 2
    }

    /// <summary>How monthly results roll up into a yearly result.</summary>
    public enum EvaluationYearlyAggregationPolicy
    {
        /// <summary>Unweighted mean of the qualifying monthly scores.</summary>
        SimpleMonthlyAverage = 1,

        /// <summary>Monthly scores weighted by that month's valid ballot count.</summary>
        VoteWeightedMonthlyAverage = 2
    }

    /// <summary>What happens when two targets tie on the ranking score.</summary>
    public enum EvaluationTieBreakPolicy
    {
        /// <summary>Tied targets share the same rank number.</summary>
        SharedRank = 1,

        /// <summary>More valid ballots wins the higher rank.</summary>
        MoreValidVotes = 2,

        /// <summary>Lower target id wins (deterministic, last resort).</summary>
        LowerTargetId = 3
    }

    /// <summary>Who may read a published result.</summary>
    public enum EvaluationPublicationAudience
    {
        /// <summary>Anonymous public visitors (and everyone above).</summary>
        Public = 1,

        /// <summary>Any authenticated user of this school.</summary>
        Authenticated = 2,

        /// <summary>Internal staff/teachers only.</summary>
        Internal = 3
    }

    /// <summary>Which score a publication ranks and shows.</summary>
    public enum EvaluationPublicationScoreType
    {
        VotingScore = 1,
        CombinedPerformanceScore = 2
    }
}
