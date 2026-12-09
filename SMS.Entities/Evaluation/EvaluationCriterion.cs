using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A single scored virtue/criterion on a template version (e.g. "Punctuality", "Subject
    /// Knowledge"). Applicability flags decide which evaluated-member types the criterion is shown
    /// for and which voter groups are asked to score it. Period creation copies these into
    /// <see cref="EvaluationPeriodCriterion"/> so historical scoring is immune to later edits.
    /// </summary>
    public class EvaluationCriterion : CommonProps
    {
        public int EvaluationTemplateVersionId { get; set; }
        public EvaluationTemplateVersion EvaluationTemplateVersion { get; set; }

        [Required, StringLength(150), Display(Name = "Criterion Name")]
        public string Name { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        [Display(Name = "Minimum Score")]
        public int MinScore { get; set; } = 1;

        [Display(Name = "Maximum Score")]
        public int MaxScore { get; set; } = 10;

        /// <summary>Only used when the version has weighted scoring enabled. 0..100.</summary>
        [Display(Name = "Weight %")]
        public decimal WeightPercent { get; set; }

        // Which evaluated-member types this criterion applies to.
        [Display(Name = "Applies to Teachers")]
        public bool AppliesToTeachers { get; set; } = true;

        [Display(Name = "Applies to Employees")]
        public bool AppliesToEmployees { get; set; } = true;

        // Which voter groups are asked this criterion.
        public bool AppliesToStudentVoters { get; set; } = true;
        public bool AppliesToTeacherVoters { get; set; } = true;
        public bool AppliesToEmployeeVoters { get; set; } = true;

        [Display(Name = "Required")]
        public bool IsRequired { get; set; } = true;

        [Display(Name = "Active")]
        public bool Status { get; set; } = true;

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; }

        [Display(Name = "Effective From")]
        public DateTime? EffectiveFrom { get; set; }

        [Display(Name = "Effective To")]
        public DateTime? EffectiveTo { get; set; }
    }
}
