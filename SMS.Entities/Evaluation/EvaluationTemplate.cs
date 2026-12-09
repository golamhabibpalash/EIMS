using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A reusable evaluation form (e.g. "Teacher Evaluation", "General Employee Evaluation", or a
    /// custom one). The actual criteria live on <see cref="EvaluationTemplateVersion"/> so editing a
    /// template never rewrites history: a new version is cut instead. A period freezes its own
    /// snapshot of a version (see <see cref="EvaluationPeriodCriterion"/>).
    /// </summary>
    public class EvaluationTemplate : CommonProps
    {
        [Required, StringLength(120), Display(Name = "Template Name")]
        public string Name { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        /// <summary>
        /// Which evaluated-member type this template is intended for. Null = usable for both
        /// teachers and other employees. Stored as <see cref="SMS.Entities.Enums.EvaluationTargetType"/>.
        /// </summary>
        [Display(Name = "Intended For")]
        public int? TargetType { get; set; }

        [Display(Name = "Active")]
        public bool Status { get; set; } = true;

        [Display(Name = "Display Order")]
        public int DisplayOrder { get; set; }

        public ICollection<EvaluationTemplateVersion> Versions { get; set; }
    }
}
