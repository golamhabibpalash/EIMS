using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// A management/authority assessment score for a target in a period — the optional third
    /// component of the combined performance score. This is not anonymous: it is entered by an
    /// authorised user and audited via CommonProps.
    /// </summary>
    public class EvaluationAuthorityAssessment : CommonProps
    {
        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        public int EvaluationTargetId { get; set; }
        public EvaluationTarget EvaluationTarget { get; set; }

        /// <summary>Score on a 0..<see cref="MaxScore"/> scale.</summary>
        public decimal Score { get; set; }

        public decimal MaxScore { get; set; } = 10m;

        [StringLength(1000)]
        public string Note { get; set; }
    }
}
