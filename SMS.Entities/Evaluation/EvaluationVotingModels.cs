using System;
using System.Collections.Generic;

namespace SMS.Entities.Evaluation
{
    /// <summary>What a voter sees for the current period (no scores of anyone, ever).</summary>
    public class VoterPeriodView
    {
        public int PeriodId { get; set; }
        public string Title { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime VotingOpensAt { get; set; }
        public DateTime VotingClosesAt { get; set; }
        public bool VotingOpenNow { get; set; }
        public int TotalTargets { get; set; }
        public int CompletedTargets { get; set; }
        public List<VoterTargetView> Targets { get; set; } = new List<VoterTargetView>();
    }

    public class VoterTargetView
    {
        public int TargetId { get; set; }
        public int TargetType { get; set; }
        public string Name { get; set; }
        public string Designation { get; set; }
        public string Photo { get; set; }
        public bool Completed { get; set; }
        public bool IsSelf { get; set; }
    }

    public class VoterCriterionView
    {
        public int PeriodCriterionId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int MinScore { get; set; }
        public int MaxScore { get; set; }
        public bool IsRequired { get; set; }
        public int DisplayOrder { get; set; }
    }

    /// <summary>A ballot the voter is submitting: one score per criterion.</summary>
    public class BallotSubmission
    {
        public int PeriodId { get; set; }
        public int TargetId { get; set; }
        public Dictionary<int, int> Scores { get; set; } = new Dictionary<int, int>(); // periodCriterionId -> score
    }
}
