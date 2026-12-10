using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Per-voter-group weight for a period that uses voter-group-weighted scoring (e.g. students
    /// 50%, teachers 30%, employees 20%). Applicable weights must total 100%.
    /// </summary>
    public class EvaluationGroupWeight : CommonProps
    {
        public int EvaluationPeriodId { get; set; }
        public EvaluationPeriod EvaluationPeriod { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationVoterType"/>.</summary>
        public int VoterType { get; set; }

        [Display(Name = "Weight %")]
        public decimal WeightPercent { get; set; }
    }
}
