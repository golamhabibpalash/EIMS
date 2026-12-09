using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// An immutable-once-used snapshot of a template's criteria set. A template keeps at most one
    /// current version; changing criteria closes the current version and opens a new one, so
    /// periods already pointing at an older version are never silently altered.
    /// </summary>
    public class EvaluationTemplateVersion : CommonProps
    {
        public int EvaluationTemplateId { get; set; }
        public EvaluationTemplate EvaluationTemplate { get; set; }

        [Display(Name = "Version")]
        public int VersionNumber { get; set; }

        [Display(Name = "Current Version")]
        public bool IsCurrent { get; set; }

        /// <summary>
        /// When true, criterion weights are applied and must total 100% for the applicable set;
        /// when false, all criteria are averaged equally.
        /// </summary>
        [Display(Name = "Weighted Scoring")]
        public bool WeightedScoringEnabled { get; set; }

        [Display(Name = "Effective From")]
        public DateTime EffectiveFrom { get; set; }

        [Display(Name = "Effective To")]
        public DateTime? EffectiveTo { get; set; }

        [StringLength(500)]
        public string Notes { get; set; }

        public ICollection<EvaluationCriterion> Criteria { get; set; }
    }
}
