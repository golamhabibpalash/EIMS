using System;
using System.Collections.Generic;
using System.Linq;
using SMS.BLL.Managers.Evaluation.Scoring;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using Xunit;

namespace SMS.Tests.Evaluation
{
    public class YearlyAggregatorTests
    {
        private readonly YearlyAggregator _agg = new();

        private static EvaluationMonthlyScoreRow M(int month, int emp, decimal voting, int votes, bool meets = true) =>
            new()
            {
                Month = month, EmployeeId = emp, TargetType = (int)EvaluationTargetType.Teacher,
                EmployeeNameSnapshot = "E" + emp, VotingScore = voting, ValidBallotCount = votes,
                MeetsParticipationThreshold = meets
            };

        [Fact]
        public void Simple_average_of_qualifying_months()
        {
            var rows = new[] { M(1, 5, 8m, 10), M(2, 5, 6m, 10) };
            var r = _agg.Aggregate(1, 2026, rows, (int)EvaluationYearlyAggregationPolicy.SimpleMonthlyAverage,
                (int)EvaluationPublicationScoreType.VotingScore, (int)EvaluationTieBreakPolicy.SharedRank, DateTime.UtcNow).Single();
            Assert.Equal(7m, r.FinalScore);
            Assert.Equal(2, r.MonthsIncluded);
        }

        [Fact]
        public void Vote_weighted_average_weights_by_ballot_count()
        {
            // (8*30 + 6*10)/40 = (240+60)/40 = 7.5
            var rows = new[] { M(1, 5, 8m, 30), M(2, 5, 6m, 10) };
            var r = _agg.Aggregate(1, 2026, rows, (int)EvaluationYearlyAggregationPolicy.VoteWeightedMonthlyAverage,
                (int)EvaluationPublicationScoreType.VotingScore, (int)EvaluationTieBreakPolicy.SharedRank, DateTime.UtcNow).Single();
            Assert.Equal(7.5m, r.FinalScore);
        }

        [Fact]
        public void Below_threshold_months_are_excluded_not_zeroed()
        {
            // Month 2 did not meet threshold -> only month 1 (8) counts; average is 8, not 4.
            var rows = new[] { M(1, 5, 8m, 10), M(2, 5, 0m, 1, meets: false) };
            var r = _agg.Aggregate(1, 2026, rows, (int)EvaluationYearlyAggregationPolicy.SimpleMonthlyAverage,
                (int)EvaluationPublicationScoreType.VotingScore, (int)EvaluationTieBreakPolicy.SharedRank, DateTime.UtcNow).Single();
            Assert.Equal(8m, r.FinalScore);
            Assert.Equal(1, r.MonthsIncluded);
            Assert.Equal(1, r.MonthsExcluded);
        }

        [Fact]
        public void Ranks_within_target_type()
        {
            var rows = new[] { M(1, 5, 9m, 10), M(1, 6, 7m, 10) };
            var res = _agg.Aggregate(1, 2026, rows, (int)EvaluationYearlyAggregationPolicy.SimpleMonthlyAverage,
                (int)EvaluationPublicationScoreType.VotingScore, (int)EvaluationTieBreakPolicy.SharedRank, DateTime.UtcNow)
                .ToDictionary(r => r.EmployeeId);
            Assert.Equal(1, res[5].Rank);
            Assert.Equal(2, res[6].Rank);
        }
    }
}
