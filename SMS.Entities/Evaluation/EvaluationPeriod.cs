using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// One monthly evaluation cycle for an academic session. On creation it freezes its own copy of
    /// the chosen template version's criteria (<see cref="EvaluationPeriodCriterion"/>), its eligible
    /// voters (<see cref="EvaluationEligibleVoter"/>) and its targets (<see cref="EvaluationTarget"/>)
    /// so later changes to employees, students or templates never rewrite a past cycle. Status
    /// follows <see cref="SMS.Entities.Enums.EvaluationPeriodStatus"/>; valid transitions are
    /// enforced server-side in EvaluationPeriodRules.
    /// </summary>
    public class EvaluationPeriod : CommonProps
    {
        public int AcademicSessionId { get; set; }
        public AcademicSession AcademicSession { get; set; }

        [Range(2000, 2100)]
        public int Year { get; set; }

        [Range(1, 12)]
        public int Month { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; }

        [StringLength(1000)]
        public string Description { get; set; }

        [Display(Name = "Period Start")]
        public DateTime StartDate { get; set; }

        [Display(Name = "Period End")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Voting Opens")]
        public DateTime VotingOpensAt { get; set; }

        [Display(Name = "Voting Closes")]
        public DateTime VotingClosesAt { get; set; }

        // Template snapshot source (the frozen criteria live in EvaluationPeriodCriterion).
        public int EvaluationTemplateId { get; set; }
        public EvaluationTemplate EvaluationTemplate { get; set; }

        public int EvaluationTemplateVersionId { get; set; }
        public EvaluationTemplateVersion EvaluationTemplateVersion { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationScoringPolicy"/>.</summary>
        public int ScoringPolicy { get; set; }

        /// <summary>Snapshot of the version's weighted-scoring flag at creation time.</summary>
        public bool WeightedScoringEnabled { get; set; }

        /// <summary>A target below this many valid ballots is flagged insufficient and excluded from rankings.</summary>
        [Display(Name = "Minimum Valid Votes")]
        public int MinParticipationThreshold { get; set; } = 5;

        // Which voter groups may participate in this period.
        public bool EligibleStudentVoters { get; set; } = true;
        public bool EligibleTeacherVoters { get; set; } = true;
        public bool EligibleEmployeeVoters { get; set; } = true;

        // Which evaluated-member types are included as targets.
        public bool IncludeTeacherTargets { get; set; } = true;
        public bool IncludeEmployeeTargets { get; set; } = true;

        // Attendance + combined performance scoring (never overwrites the raw voting score).
        [Display(Name = "Integrate Attendance")]
        public bool AttendanceIntegrationEnabled { get; set; }

        [Display(Name = "Combined Scoring")]
        public bool CombinedScoringEnabled { get; set; }

        [Display(Name = "Voting Weight %")]
        public decimal VotingWeightPercent { get; set; } = 100m;

        [Display(Name = "Attendance Weight %")]
        public decimal AttendanceWeightPercent { get; set; }

        [Display(Name = "Management Weight %")]
        public decimal ManagementWeightPercent { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationYearlyAggregationPolicy"/>.</summary>
        public int YearlyAggregationPolicy { get; set; } = (int)Enums.EvaluationYearlyAggregationPolicy.SimpleMonthlyAverage;

        /// <summary><see cref="SMS.Entities.Enums.EvaluationTieBreakPolicy"/>.</summary>
        public int TieBreakPolicy { get; set; } = (int)Enums.EvaluationTieBreakPolicy.SharedRank;

        /// <summary><see cref="SMS.Entities.Enums.EvaluationPeriodStatus"/>.</summary>
        public int Status { get; set; } = (int)Enums.EvaluationPeriodStatus.Draft;

        public DateTime? CalculatedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        [StringLength(450)]
        public string ApprovedBy { get; set; }

        /// <summary>Set when an attendance correction invalidates a Calculated/Approved result.</summary>
        public bool NeedsRecalc { get; set; }

        public ICollection<EvaluationPeriodCriterion> Criteria { get; set; }
        public ICollection<EvaluationGroupWeight> GroupWeights { get; set; }
    }
}
