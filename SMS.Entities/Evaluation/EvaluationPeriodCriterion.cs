using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A period's own frozen copy of a criterion, taken from the chosen template version when the
    /// period is created. Ballots score against THESE rows, never the live template criteria, so
    /// editing a template or cutting a new version never changes a past period's scoring.
    /// </summary>
    public class EvaluationPeriodCriterion : CommonProps
    {
        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        /// <summary>The template criterion this was copied from (informational only; may be null if later deleted).</summary>
        public int? SourceCriterionId { get; set; }

        [Required, StringLength(150)]
        public string Name { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        public int MinScore { get; set; } = 1;
        public int MaxScore { get; set; } = 10;
        public decimal WeightPercent { get; set; }

        public bool AppliesToTeachers { get; set; } = true;
        public bool AppliesToEmployees { get; set; } = true;
        public bool AppliesToStudentVoters { get; set; } = true;
        public bool AppliesToTeacherVoters { get; set; } = true;
        public bool AppliesToEmployeeVoters { get; set; } = true;

        public bool IsRequired { get; set; } = true;
        public int DisplayOrder { get; set; }
    }
}
