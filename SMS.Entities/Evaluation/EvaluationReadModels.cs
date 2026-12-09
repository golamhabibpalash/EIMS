using System;
using System.Collections.Generic;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Cross-layer read/projection models for the evaluation module. These carry no voter identity
    /// alongside scores — anything derived from ballots exposes only the coarse voter group.
    /// </summary>

    /// <summary>A person pulled from the existing Student/Employee tables for eligibility snapshots.</summary>
    public class EvaluationDirectoryPerson
    {
        public int ReferenceId { get; set; }          // Student.Id or Employee.Id
        public int VoterOrTargetTypeValue { get; set; } // EvaluationVoterType / EvaluationTargetType
        public string Name { get; set; }
        public string NameBangla { get; set; }
        public string Designation { get; set; }
        public string EmployeeType { get; set; }
        public string Photo { get; set; }
        public string MachineUserId { get; set; }
        public bool Active { get; set; }
    }

    /// <summary>
    /// One anonymous criterion score, tagged only with its target and coarse voter group, used by the
    /// scoring engine. Deliberately contains NO voter id and no ballot id correlation to a voter.
    /// </summary>
    public class EvaluationScoreRow
    {
        public int EvaluationTargetId { get; set; }
        public int BallotId { get; set; }             // groups scores into one ballot; not voter-linked
        public int VoterGroup { get; set; }           // EvaluationVoterType
        public int EvaluationPeriodCriterionId { get; set; }
        public int Score { get; set; }
    }

    /// <summary>Per-target ballot counts broken down by voter group (for participation + group weighting).</summary>
    public class EvaluationBallotCountRow
    {
        public int EvaluationTargetId { get; set; }
        public int VoterGroup { get; set; }
        public int BallotCount { get; set; }
    }

    /// <summary>A monthly result feeding yearly aggregation.</summary>
    public class EvaluationMonthlyScoreRow
    {
        public int Month { get; set; }
        public int EmployeeId { get; set; }
        public int TargetType { get; set; }
        public string EmployeeNameSnapshot { get; set; }
        public string DesignationSnapshot { get; set; }
        public decimal VotingScore { get; set; }
        public decimal? CombinedScore { get; set; }
        public int ValidBallotCount { get; set; }
        public bool MeetsParticipationThreshold { get; set; }
    }
}
