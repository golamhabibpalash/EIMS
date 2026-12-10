using System.Collections.Generic;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Enums;
using Xunit;

namespace SMS.Tests.Evaluation
{
    public class EvaluationPeriodRulesTests
    {
        [Theory]
        [InlineData(EvaluationPeriodStatus.Draft, EvaluationPeriodStatus.Open, true)]
        [InlineData(EvaluationPeriodStatus.Open, EvaluationPeriodStatus.Closed, true)]
        [InlineData(EvaluationPeriodStatus.Closed, EvaluationPeriodStatus.Processing, true)]
        [InlineData(EvaluationPeriodStatus.Processing, EvaluationPeriodStatus.Calculated, true)]
        [InlineData(EvaluationPeriodStatus.Calculated, EvaluationPeriodStatus.Approved, true)]
        [InlineData(EvaluationPeriodStatus.Approved, EvaluationPeriodStatus.Published, true)]
        [InlineData(EvaluationPeriodStatus.Published, EvaluationPeriodStatus.Approved, true)]
        [InlineData(EvaluationPeriodStatus.Draft, EvaluationPeriodStatus.Published, false)]
        [InlineData(EvaluationPeriodStatus.Open, EvaluationPeriodStatus.Calculated, false)]
        [InlineData(EvaluationPeriodStatus.Cancelled, EvaluationPeriodStatus.Open, false)]
        [InlineData(EvaluationPeriodStatus.Published, EvaluationPeriodStatus.Draft, false)]
        public void CanTransition_matches_the_state_machine(EvaluationPeriodStatus from, EvaluationPeriodStatus to, bool expected) =>
            Assert.Equal(expected, EvaluationPeriodRules.CanTransition(from, to));

        [Fact]
        public void Weights_valid_only_when_they_total_100_under_weighted_scoring()
        {
            Assert.True(EvaluationPeriodRules.WeightsValid(true, new[] { 70m, 30m }));
            Assert.False(EvaluationPeriodRules.WeightsValid(true, new[] { 70m, 20m }));
            Assert.True(EvaluationPeriodRules.WeightsValid(false, new[] { 10m })); // ignored when not weighted
        }

        [Fact]
        public void Group_weights_valid_only_for_group_policy_summing_to_100()
        {
            Assert.True(EvaluationPeriodRules.GroupWeightsValid((int)EvaluationScoringPolicy.VoterGroupWeighted, new[] { 50m, 30m, 20m }));
            Assert.False(EvaluationPeriodRules.GroupWeightsValid((int)EvaluationScoringPolicy.VoterGroupWeighted, new[] { 50m, 30m }));
            Assert.True(EvaluationPeriodRules.GroupWeightsValid((int)EvaluationScoringPolicy.EqualIndividual, new List<decimal> { 1m }));
        }
    }
}
