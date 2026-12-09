using System;
using System.Collections.Generic;

namespace SMS.Entities.Evaluation
{
    /// <summary>Authority input for creating or editing a period (before it is frozen/opened).</summary>
    public class EvaluationPeriodEditModel
    {
        public int Id { get; set; }
        public int AcademicSessionId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime VotingOpensAt { get; set; }
        public DateTime VotingClosesAt { get; set; }

        public int EvaluationTemplateId { get; set; }
        public int EvaluationTemplateVersionId { get; set; }

        public int ScoringPolicy { get; set; }
        public int MinParticipationThreshold { get; set; } = 5;

        public bool EligibleStudentVoters { get; set; } = true;
        public bool EligibleTeacherVoters { get; set; } = true;
        public bool EligibleEmployeeVoters { get; set; } = true;
        public bool IncludeTeacherTargets { get; set; } = true;
        public bool IncludeEmployeeTargets { get; set; } = true;

        public bool AttendanceIntegrationEnabled { get; set; }
        public bool CombinedScoringEnabled { get; set; }
        public decimal VotingWeightPercent { get; set; } = 100m;
        public decimal AttendanceWeightPercent { get; set; }
        public decimal ManagementWeightPercent { get; set; }

        public int YearlyAggregationPolicy { get; set; } = 1;
        public int TieBreakPolicy { get; set; } = 1;

        /// <summary>Voter-group weights (voterType -> weight%) for group-weighted scoring.</summary>
        public Dictionary<int, decimal> GroupWeights { get; set; } = new Dictionary<int, decimal>();
    }
}
