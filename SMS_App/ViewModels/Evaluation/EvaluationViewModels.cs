using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using SMS.Entities.Evaluation;

namespace SMS_App.ViewModels.Evaluation
{
    public class EvaluationDashboardVM
    {
        public int TotalPeriods { get; set; }
        public int OpenPeriods { get; set; }
        public int AwaitingApproval { get; set; }
        public int Published { get; set; }
        public List<EvaluationPeriod> Recent { get; set; } = new();
    }

    public class TemplateCreateVM
    {
        [Required, StringLength(120), Display(Name = "Template Name")]
        public string Name { get; set; }
        [StringLength(500)]
        public string Description { get; set; }
        /// <summary>Null = both; 1 Teacher; 2 Employee.</summary>
        [Display(Name = "Intended For")]
        public int? TargetType { get; set; }
    }

    /// <summary>One finalized month in a staff member's own evaluation history.</summary>
    public class MyEvaluationHistoryRow
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string Title { get; set; }
        public decimal? Score { get; set; }
        public int? Rank { get; set; }
        public int ValidBallotCount { get; set; }
        public bool MeetsThreshold { get; set; }
    }

    public class CriterionRowVM
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public int MinScore { get; set; } = 1;
        public int MaxScore { get; set; } = 10;
        public decimal WeightPercent { get; set; }
        public bool IsRequired { get; set; } = true;
        public bool AppliesToTeachers { get; set; } = true;
        public bool AppliesToEmployees { get; set; } = true;
        public bool AppliesToStudentVoters { get; set; } = true;
        public bool AppliesToTeacherVoters { get; set; } = true;
        public bool AppliesToEmployeeVoters { get; set; } = true;
    }

    public class VersionEditVM
    {
        public int TemplateId { get; set; }
        public string TemplateName { get; set; }
        public bool WeightedScoring { get; set; }
        public string Notes { get; set; }
        public List<CriterionRowVM> Criteria { get; set; } = new();
    }

    /// <summary>Flattened for the period create/edit form. Mirrors EvaluationPeriodEditModel.</summary>
    public class PeriodFormVM
    {
        public int Id { get; set; }
        [Display(Name = "Academic Session")] public int AcademicSessionId { get; set; }
        public int Year { get; set; }
        [Range(1, 12)] public int Month { get; set; }
        [Required, StringLength(150)] public string Title { get; set; }
        [StringLength(1000)] public string Description { get; set; }
        [DataType(DataType.Date)] public System.DateTime StartDate { get; set; }
        [DataType(DataType.Date)] public System.DateTime EndDate { get; set; }
        public System.DateTime VotingOpensAt { get; set; }
        public System.DateTime VotingClosesAt { get; set; }
        public int EvaluationTemplateId { get; set; }
        public int EvaluationTemplateVersionId { get; set; }
        public int ScoringPolicy { get; set; } = 1;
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
        public decimal StudentGroupWeight { get; set; }
        public decimal TeacherGroupWeight { get; set; }
        public decimal EmployeeGroupWeight { get; set; }
    }
}
