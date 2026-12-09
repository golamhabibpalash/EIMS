using System;
using System.Collections.Generic;
using System.Linq;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation.Scoring
{
    /// <summary>
    /// Pure yearly aggregation of monthly results. Months where a target did not meet the monthly
    /// participation threshold are excluded (counted, never zeroed). Supports a simple monthly mean
    /// and a ballot-count-weighted mean. Ranks within target type.
    /// </summary>
    public class YearlyAggregator
    {
        public const int Scale = 4;

        public List<EvaluationYearlyResult> Aggregate(
            int academicSessionId, int year,
            IReadOnlyList<EvaluationMonthlyScoreRow> monthlyRows,
            int aggregationPolicy, int scoreType, int tieBreakPolicy, DateTime nowUtc)
        {
            bool useCombined = scoreType == (int)EvaluationPublicationScoreType.CombinedPerformanceScore;

            var results = new List<EvaluationYearlyResult>();
            foreach (var g in monthlyRows.GroupBy(r => new { r.EmployeeId, r.TargetType }))
            {
                var included = g.Where(r => r.MeetsParticipationThreshold).ToList();
                int excluded = g.Count() - included.Count;

                // Only aggregate a score component that exists for every included month.
                var usable = useCombined
                    ? included.Where(r => r.CombinedScore.HasValue).ToList()
                    : included;

                decimal final = 0m;
                if (usable.Count > 0)
                {
                    Func<EvaluationMonthlyScoreRow, decimal> val = r => useCombined ? r.CombinedScore.Value : r.VotingScore;
                    if (aggregationPolicy == (int)EvaluationYearlyAggregationPolicy.VoteWeightedMonthlyAverage)
                    {
                        decimal totalVotes = usable.Sum(r => r.ValidBallotCount);
                        final = totalVotes > 0
                            ? Round(usable.Sum(r => val(r) * r.ValidBallotCount) / totalVotes)
                            : Round(usable.Average(val));
                    }
                    else
                    {
                        final = Round(usable.Average(val));
                    }
                }

                var latest = g.OrderByDescending(r => r.Month).First();
                results.Add(new EvaluationYearlyResult
                {
                    AcademicSessionId = academicSessionId,
                    Year = year,
                    EmployeeId = g.Key.EmployeeId,
                    TargetType = g.Key.TargetType,
                    EmployeeNameSnapshot = latest.EmployeeNameSnapshot,
                    DesignationSnapshot = latest.DesignationSnapshot,
                    AggregationPolicy = aggregationPolicy,
                    ScoreType = scoreType,
                    FinalScore = final,
                    MonthsIncluded = usable.Count,
                    MonthsExcluded = excluded + (included.Count - usable.Count),
                    CalculatedAt = nowUtc
                });
            }

            AssignRanks(results, tieBreakPolicy);
            return results;
        }

        private static void AssignRanks(List<EvaluationYearlyResult> results, int tieBreakPolicy)
        {
            foreach (var typeGroup in results.Where(r => r.MonthsIncluded > 0).GroupBy(r => r.TargetType))
            {
                var ordered = typeGroup.OrderByDescending(r => r.FinalScore).ThenBy(r => r.EmployeeId).ToList();
                int rank = 0, index = 0;
                decimal? prev = null;
                foreach (var r in ordered)
                {
                    index++;
                    bool tie = prev.HasValue && r.FinalScore == prev.Value && tieBreakPolicy == (int)EvaluationTieBreakPolicy.SharedRank;
                    rank = tie ? rank : index;
                    r.Rank = rank;
                    prev = r.FinalScore;
                }
            }
        }

        public static decimal Round(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);
    }
}
