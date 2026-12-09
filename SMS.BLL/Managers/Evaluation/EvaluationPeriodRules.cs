using System.Collections.Generic;
using System.Linq;
using SMS.Entities.Enums;

namespace SMS.BLL.Managers.Evaluation
{
    /// <summary>
    /// Pure rules for evaluation periods: which status transitions are legal, and the configuration
    /// invariants (weights totalling 100, sane voting window). No I/O, so fully unit-testable.
    /// </summary>
    public static class EvaluationPeriodRules
    {
        private static readonly Dictionary<EvaluationPeriodStatus, EvaluationPeriodStatus[]> Allowed =
            new Dictionary<EvaluationPeriodStatus, EvaluationPeriodStatus[]>
            {
                [EvaluationPeriodStatus.Draft] = new[] { EvaluationPeriodStatus.Scheduled, EvaluationPeriodStatus.Open, EvaluationPeriodStatus.Cancelled },
                [EvaluationPeriodStatus.Scheduled] = new[] { EvaluationPeriodStatus.Open, EvaluationPeriodStatus.Draft, EvaluationPeriodStatus.Cancelled },
                [EvaluationPeriodStatus.Open] = new[] { EvaluationPeriodStatus.Closed, EvaluationPeriodStatus.Cancelled },
                [EvaluationPeriodStatus.Closed] = new[] { EvaluationPeriodStatus.Open, EvaluationPeriodStatus.Processing, EvaluationPeriodStatus.Cancelled },
                [EvaluationPeriodStatus.Processing] = new[] { EvaluationPeriodStatus.Calculated, EvaluationPeriodStatus.Closed },
                [EvaluationPeriodStatus.Calculated] = new[] { EvaluationPeriodStatus.Approved, EvaluationPeriodStatus.Processing, EvaluationPeriodStatus.Closed },
                [EvaluationPeriodStatus.Approved] = new[] { EvaluationPeriodStatus.Published, EvaluationPeriodStatus.Calculated, EvaluationPeriodStatus.Processing },
                [EvaluationPeriodStatus.Published] = new[] { EvaluationPeriodStatus.Approved },
                [EvaluationPeriodStatus.Cancelled] = new EvaluationPeriodStatus[0],
            };

        public static bool CanTransition(EvaluationPeriodStatus from, EvaluationPeriodStatus to) =>
            Allowed.TryGetValue(from, out var next) && next.Contains(to);

        public static bool IsEditableConfig(EvaluationPeriodStatus status) =>
            status == EvaluationPeriodStatus.Draft || status == EvaluationPeriodStatus.Scheduled;

        /// <summary>Voting is only accepted while Open and inside the voting window (checked against the server clock by the caller).</summary>
        public static bool IsVotingPhase(EvaluationPeriodStatus status) => status == EvaluationPeriodStatus.Open;

        /// <summary>Results exist only from Calculated onward.</summary>
        public static bool HasResults(EvaluationPeriodStatus status) =>
            status == EvaluationPeriodStatus.Calculated || status == EvaluationPeriodStatus.Approved || status == EvaluationPeriodStatus.Published;

        /// <summary>Validates that the applicable criterion weights total 100% when weighted scoring is on.</summary>
        public static bool WeightsValid(bool weightedScoring, IEnumerable<decimal> applicableWeights, decimal tolerance = 0.01m)
        {
            if (!weightedScoring) return true;
            decimal sum = applicableWeights.Sum();
            return sum >= 100m - tolerance && sum <= 100m + tolerance;
        }

        /// <summary>Validates that voter-group weights total 100% when group-weighted scoring is used.</summary>
        public static bool GroupWeightsValid(int scoringPolicy, IEnumerable<decimal> groupWeights, decimal tolerance = 0.01m)
        {
            if (scoringPolicy != (int)EvaluationScoringPolicy.VoterGroupWeighted) return true;
            decimal sum = groupWeights.Sum();
            return sum >= 100m - tolerance && sum <= 100m + tolerance;
        }
    }
}
