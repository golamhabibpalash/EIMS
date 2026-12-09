using System.Collections.Generic;
using System.Linq;
using SMS.BLL.Managers.Evaluation.Scoring;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using Xunit;

namespace SMS.Tests.Evaluation
{
    /// <summary>Pure scoring-engine behaviour: averages, weighting, group weighting, thresholds, ranking.</summary>
    public class EvaluationScoringEngineTests
    {
        private readonly EvaluationScoringEngine _engine = new();

        private static EvaluationScoreRow Row(int target, int ballot, EvaluationVoterType grp, int crit, int score) =>
            new() { EvaluationTargetId = target, BallotId = ballot, VoterGroup = (int)grp, EvaluationPeriodCriterionId = crit, Score = score };

        private static ScoringRequest Req(IEnumerable<EvaluationScoreRow> rows, IEnumerable<ScoringCriterion> criteria,
            bool weighted = false, int policy = (int)EvaluationScoringPolicy.EqualIndividual,
            IEnumerable<ScoringGroupWeight> groups = null, int minParticipation = 0,
            IReadOnlyDictionary<int, int> targetTypes = null, IEnumerable<int> allTargets = null) =>
            new()
            {
                Scores = rows.ToList(),
                Criteria = criteria.ToList(),
                WeightedScoring = weighted,
                ScoringPolicy = policy,
                GroupWeights = (groups ?? new List<ScoringGroupWeight>()).ToList(),
                MinParticipationThreshold = minParticipation,
                TargetTypes = targetTypes ?? new Dictionary<int, int> { { 1, (int)EvaluationTargetType.Teacher } },
                TieBreakPolicy = (int)EvaluationTieBreakPolicy.SharedRank,
                AllTargetIds = (allTargets ?? new[] { 1 }).ToList()
            };

        private static ScoringCriterion C(int id, decimal weight = 0, bool required = true) =>
            new() { PeriodCriterionId = id, WeightPercent = weight, IsRequired = required };

        [Fact]
        public void Equal_scoring_is_mean_of_criterion_averages()
        {
            // Two ballots, two criteria. c1 avg=(8+6)/2=7, c2 avg=(10+4)/2=7 => overall 7.
            var rows = new[]
            {
                Row(1, 100, EvaluationVoterType.Student, 1, 8), Row(1, 100, EvaluationVoterType.Student, 2, 10),
                Row(1, 101, EvaluationVoterType.Student, 1, 6), Row(1, 101, EvaluationVoterType.Student, 2, 4),
            };
            var res = _engine.Compute(Req(rows, new[] { C(1), C(2) })).Single();
            Assert.Equal(2, res.ValidBallotCount);
            Assert.Equal(7.0m, res.VotingScore);
        }

        [Fact]
        public void Weighted_scoring_applies_and_renormalises_over_scored_criteria()
        {
            // c1 avg 8 weight 70, c2 avg 4 weight 30 => (8*70 + 4*30)/100 = 6.8
            var rows = new[] { Row(1, 100, EvaluationVoterType.Student, 1, 8), Row(1, 100, EvaluationVoterType.Student, 2, 4) };
            var res = _engine.Compute(Req(rows, new[] { C(1, 70), C(2, 30) }, weighted: true)).Single();
            Assert.Equal(6.8m, res.VotingScore);
        }

        [Fact]
        public void Missing_criterion_is_excluded_not_treated_as_zero()
        {
            // Only c1 scored (8); c2 never scored. Weighted 70/30 -> renormalises to c1 only => 8, not 5.6.
            var rows = new[] { Row(1, 100, EvaluationVoterType.Student, 1, 8) };
            var res = _engine.Compute(Req(rows, new[] { C(1, 70), C(2, 30) }, weighted: true)).Single();
            Assert.Equal(8m, res.VotingScore);
            Assert.Single(res.Criteria);
        }

        [Fact]
        public void Group_weighting_blends_group_scores_by_configured_weight()
        {
            // Students avg 10 (weight 50), Teachers avg 6 (weight 50) => 8.
            var rows = new[]
            {
                Row(1, 100, EvaluationVoterType.Student, 1, 10),
                Row(1, 200, EvaluationVoterType.Teacher, 1, 6),
            };
            var groups = new[]
            {
                new ScoringGroupWeight { VoterGroup = (int)EvaluationVoterType.Student, WeightPercent = 50 },
                new ScoringGroupWeight { VoterGroup = (int)EvaluationVoterType.Teacher, WeightPercent = 50 },
            };
            var res = _engine.Compute(Req(rows, new[] { C(1) }, policy: (int)EvaluationScoringPolicy.VoterGroupWeighted, groups: groups)).Single();
            Assert.Equal(8m, res.VotingScore);
        }

        [Fact]
        public void Group_weighting_renormalises_when_a_group_did_not_vote()
        {
            // Only students voted (avg 9) though students 50 / teachers 50 configured => stays 9, not 4.5.
            var rows = new[] { Row(1, 100, EvaluationVoterType.Student, 1, 9) };
            var groups = new[]
            {
                new ScoringGroupWeight { VoterGroup = (int)EvaluationVoterType.Student, WeightPercent = 50 },
                new ScoringGroupWeight { VoterGroup = (int)EvaluationVoterType.Teacher, WeightPercent = 50 },
            };
            var res = _engine.Compute(Req(rows, new[] { C(1) }, policy: (int)EvaluationScoringPolicy.VoterGroupWeighted, groups: groups)).Single();
            Assert.Equal(9m, res.VotingScore);
        }

        [Fact]
        public void Below_threshold_targets_are_flagged_and_not_ranked()
        {
            var rows = new[] { Row(1, 100, EvaluationVoterType.Student, 1, 7) };
            var res = _engine.Compute(Req(rows, new[] { C(1) }, minParticipation: 5)).Single();
            Assert.False(res.MeetsParticipationThreshold);
            Assert.Null(res.Rank);
        }

        [Fact]
        public void Ranking_orders_qualifying_targets_and_shares_rank_on_tie()
        {
            var rows = new[]
            {
                Row(1, 1, EvaluationVoterType.Student, 1, 10), // target 1 -> 10
                Row(2, 2, EvaluationVoterType.Student, 1, 10), // target 2 -> 10 (tie)
                Row(3, 3, EvaluationVoterType.Student, 1, 5),  // target 3 -> 5
            };
            var req = Req(rows, new[] { C(1) },
                targetTypes: new Dictionary<int, int> { { 1, 1 }, { 2, 1 }, { 3, 1 } },
                allTargets: new[] { 1, 2, 3 });
            var res = _engine.Compute(req).ToDictionary(r => r.TargetId);
            Assert.Equal(1, res[1].Rank);
            Assert.Equal(1, res[2].Rank); // shared
            Assert.Equal(3, res[3].Rank); // skips 2
        }

        [Fact]
        public void Averages_use_decimal_rounding_not_float_drift()
        {
            // (1+2)/3 style: scores 1,1,2 -> avg 1.3333 at 4dp.
            var rows = new[]
            {
                Row(1, 1, EvaluationVoterType.Student, 1, 1),
                Row(1, 2, EvaluationVoterType.Student, 1, 1),
                Row(1, 3, EvaluationVoterType.Student, 1, 2),
            };
            var res = _engine.Compute(Req(rows, new[] { C(1) }, allTargets: new[] { 1 })).Single();
            Assert.Equal(1.3333m, res.VotingScore);
        }
    }
}
