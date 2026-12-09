using System;
using System.Collections.Generic;
using System.Linq;
using SMS.Entities.Enums;

namespace SMS.BLL.Managers.Evaluation.Scoring
{
    /// <summary>
    /// Pure, side-effect-free voting-score computation. All arithmetic is <see cref="decimal"/> with a
    /// single, consistent rounding rule (4 dp, away-from-zero) so aggregation never drifts the way
    /// floating point would. It is deliberately free of EF and I/O so it can be unit-tested in isolation.
    ///
    /// Key rules honoured here:
    /// - A criterion average is the mean of the integer scores actually given for it; a criterion with
    ///   no scores is excluded, not treated as zero.
    /// - Weighted scoring renormalises weights across the criteria that were actually scored, so a
    ///   missing criterion lowers no one's score to zero.
    /// - Voter-group weighting computes each present group's score, then blends groups by configured
    ///   weight, renormalised across groups that actually voted.
    /// - A target below the participation threshold is still scored but flagged and left out of ranking.
    /// </summary>
    public class EvaluationScoringEngine
    {
        public const int Scale = 4;

        public List<ScoredTarget> Compute(ScoringRequest req)
        {
            var results = new List<ScoredTarget>();
            var scoresByTarget = req.Scores.GroupBy(s => s.EvaluationTargetId).ToDictionary(g => g.Key, g => g.ToList());

            foreach (var targetId in req.AllTargetIds)
            {
                scoresByTarget.TryGetValue(targetId, out var rows);
                rows ??= new List<SMS.Entities.Evaluation.EvaluationScoreRow>();

                var ballotGroups = rows.GroupBy(r => r.BallotId).ToList();
                int valid = ballotGroups.Count;

                var st = new ScoredTarget
                {
                    TargetId = targetId,
                    ValidBallotCount = valid,
                    StudentBallotCount = CountBallotsInGroup(ballotGroups, EvaluationVoterType.Student),
                    TeacherBallotCount = CountBallotsInGroup(ballotGroups, EvaluationVoterType.Teacher),
                    EmployeeBallotCount = CountBallotsInGroup(ballotGroups, EvaluationVoterType.Employee),
                    MeetsParticipationThreshold = valid >= req.MinParticipationThreshold
                };

                // Criterion-wise averages across all ballots (for display), regardless of policy.
                st.Criteria = CriterionAverages(rows, req.Criteria);

                st.VotingScore = req.ScoringPolicy == (int)EvaluationScoringPolicy.VoterGroupWeighted
                    ? GroupWeightedScore(rows, req)
                    : OverallScore(rows, req.Criteria, req.WeightedScoring);

                results.Add(st);
            }

            AssignRanks(results, req, selectCombined: null);
            return results;
        }

        /// <summary>Ranks targets within their target type by the given score selector, honouring the tie-break policy.</summary>
        public void AssignRanks(IEnumerable<ScoredTarget> targets, ScoringRequest req, Func<ScoredTarget, decimal> selectCombined)
        {
            Func<ScoredTarget, decimal> score = selectCombined ?? (t => t.VotingScore);
            foreach (var typeGroup in targets.Where(t => t.MeetsParticipationThreshold)
                                             .GroupBy(t => req.TargetTypes.TryGetValue(t.TargetId, out var tt) ? tt : 0))
            {
                var ordered = typeGroup
                    .OrderByDescending(score)
                    .ThenByDescending(t => t.ValidBallotCount)
                    .ThenBy(t => t.TargetId)
                    .ToList();

                int rank = 0, index = 0;
                decimal? prev = null;
                int prevVotes = -1;
                foreach (var t in ordered)
                {
                    index++;
                    decimal s = score(t);
                    bool tie = prev.HasValue && s == prev.Value &&
                               (req.TieBreakPolicy == (int)EvaluationTieBreakPolicy.SharedRank ||
                                (req.TieBreakPolicy == (int)EvaluationTieBreakPolicy.MoreValidVotes && t.ValidBallotCount == prevVotes));
                    rank = tie ? rank : index;
                    t.Rank = rank;
                    prev = s;
                    prevVotes = t.ValidBallotCount;
                }
            }
            // Targets below threshold keep Rank = null.
            foreach (var t in targets.Where(t => !t.MeetsParticipationThreshold)) t.Rank = null;
        }

        private static int CountBallotsInGroup(List<IGrouping<int, SMS.Entities.Evaluation.EvaluationScoreRow>> ballotGroups, EvaluationVoterType group) =>
            ballotGroups.Count(bg => bg.First().VoterGroup == (int)group);

        private static List<ScoredCriterion> CriterionAverages(
            List<SMS.Entities.Evaluation.EvaluationScoreRow> rows, IReadOnlyList<ScoringCriterion> criteria)
        {
            var byCriterion = rows.GroupBy(r => r.EvaluationPeriodCriterionId)
                .ToDictionary(g => g.Key, g => (Avg: Round(g.Average(x => (decimal)x.Score)), Count: g.Count()));

            var list = new List<ScoredCriterion>();
            foreach (var c in criteria)
            {
                if (!byCriterion.TryGetValue(c.PeriodCriterionId, out var agg)) continue;
                list.Add(new ScoredCriterion
                {
                    PeriodCriterionId = c.PeriodCriterionId,
                    Average = agg.Avg,
                    WeightPercent = c.WeightPercent,
                    BallotCount = agg.Count
                });
            }
            return list;
        }

        /// <summary>Overall score from a pooled set of rows, combining criteria by weight (renormalised) or equally.</summary>
        private static decimal OverallScore(
            List<SMS.Entities.Evaluation.EvaluationScoreRow> rows, IReadOnlyList<ScoringCriterion> criteria, bool weighted)
        {
            var averages = CriterionAverages(rows, criteria);
            if (averages.Count == 0) return 0m;

            if (weighted)
            {
                decimal weightSum = averages.Sum(a => a.WeightPercent);
                if (weightSum <= 0m) return Round(averages.Average(a => a.Average)); // no weights -> equal
                decimal acc = averages.Sum(a => a.Average * a.WeightPercent);
                return Round(acc / weightSum);
            }
            return Round(averages.Average(a => a.Average));
        }

        /// <summary>Per-group score, then blend groups by configured weight renormalised over groups that voted.</summary>
        private static decimal GroupWeightedScore(
            List<SMS.Entities.Evaluation.EvaluationScoreRow> rows, ScoringRequest req)
        {
            var weightByGroup = (req.GroupWeights ?? new List<ScoringGroupWeight>())
                .ToDictionary(g => g.VoterGroup, g => g.WeightPercent);

            var perGroup = new List<(decimal Score, decimal Weight)>();
            foreach (var grp in rows.GroupBy(r => r.VoterGroup))
            {
                decimal groupScore = OverallScore(grp.ToList(), req.Criteria, req.WeightedScoring);
                decimal weight = weightByGroup.TryGetValue(grp.Key, out var w) ? w : 0m;
                perGroup.Add((groupScore, weight));
            }
            if (perGroup.Count == 0) return 0m;

            decimal totalWeight = perGroup.Sum(p => p.Weight);
            if (totalWeight <= 0m) return Round(perGroup.Average(p => p.Score)); // no weights -> equal across present groups
            decimal acc = perGroup.Sum(p => p.Score * p.Weight);
            return Round(acc / totalWeight);
        }

        public static decimal Round(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);
    }
}
