namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Criterion-wise average for a monthly result. Not emitted/shown for targets below the
    /// participation threshold (the sensitive detail is withheld).
    /// </summary>
    public class EvaluationMonthlyCriterionScore
    {
        public int Id { get; set; }

        public int EvaluationMonthlyResultId { get; set; }
        public EvaluationMonthlyResult EvaluationMonthlyResult { get; set; }

        public int EvaluationPeriodCriterionId { get; set; }
        public EvaluationPeriodCriterion EvaluationPeriodCriterion { get; set; }

        public decimal AverageScore { get; set; }
        public decimal WeightPercent { get; set; }
        public int BallotCount { get; set; }
    }
}
