namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// One criterion score on an anonymous ballot. References the period's frozen criterion snapshot
    /// (<see cref="EvaluationPeriodCriterion"/>), not the live template criterion.
    /// </summary>
    public class EvaluationBallotScore
    {
        public int Id { get; set; }

        public int EvaluationBallotId { get; set; }
        public EvaluationBallot EvaluationBallot { get; set; }

        public int EvaluationPeriodCriterionId { get; set; }
        public EvaluationPeriodCriterion EvaluationPeriodCriterion { get; set; }

        /// <summary>Integer score within the criterion's [MinScore, MaxScore] (1..10 by default).</summary>
        public int Score { get; set; }
    }
}
