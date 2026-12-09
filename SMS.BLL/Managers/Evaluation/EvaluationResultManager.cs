using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SMS.BLL.Contracts.Evaluation;
using SMS.BLL.Managers.Evaluation.Scoring;
using SMS.DAL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation
{
    /// <summary>
    /// Orchestrates calculation: pulls anonymous ballots and (optionally) attendance + management
    /// assessments, runs the pure engines, and writes frozen monthly/yearly results. The raw voting
    /// score is always stored untouched; the combined score is a separate, optional column.
    /// </summary>
    public class EvaluationResultManager : IEvaluationResultManager
    {
        private readonly IEvaluationPeriodRepository _periods;
        private readonly IEvaluationBallotRepository _ballots;
        private readonly IEvaluationResultRepository _results;
        private readonly IEvaluationAuditRepository _audit;
        private readonly EvaluationScoringEngine _engine = new EvaluationScoringEngine();
        private readonly YearlyAggregator _yearly = new YearlyAggregator();

        public EvaluationResultManager(IEvaluationPeriodRepository periods, IEvaluationBallotRepository ballots,
            IEvaluationResultRepository results, IEvaluationAuditRepository audit)
        {
            _periods = periods; _ballots = ballots; _results = results; _audit = audit;
        }

        public Task<List<EvaluationMonthlyResult>> GetMonthlyResultsAsync(int periodId) => _results.GetMonthlyResultsAsync(periodId);
        public Task<EvaluationMonthlyResult> GetMonthlyResultDetailAsync(int periodId, int targetId) => _results.GetMonthlyResultWithCriteriaAsync(periodId, targetId);
        public Task<List<EvaluationYearlyResult>> GetYearlyResultsAsync(int academicSessionId, int year) => _results.GetYearlyResultsAsync(academicSessionId, year);
        public Task<List<EvaluationAttendanceSnapshot>> GetAttendanceSnapshotsAsync(int periodId) => _results.GetAttendanceSnapshotsAsync(periodId);
        public Task<List<EvaluationAuthorityAssessment>> GetAuthorityAssessmentsAsync(int periodId) => _results.GetAuthorityAssessmentsAsync(periodId);

        public async Task<EvaluationOperationResult> SaveAuthorityAssessmentAsync(int periodId, int targetId, decimal score, decimal maxScore, string note, string userId, DateTime now)
        {
            var period = await _periods.GetByIdAsync(periodId);
            if (period == null) return EvaluationOperationResult.Fail("Period not found.");
            if (period.Status == (int)EvaluationPeriodStatus.Published)
                return EvaluationOperationResult.Fail("Cannot change assessments after publication.");
            if (maxScore <= 0) maxScore = 10m;
            if (score < 0 || score > maxScore) return EvaluationOperationResult.Fail($"Score must be between 0 and {maxScore}.");

            var target = (await _periods.GetTargetsAsync(periodId)).FirstOrDefault(t => t.Id == targetId);
            if (target == null) return EvaluationOperationResult.Fail("The member is not part of this period.");

            await _results.UpsertAuthorityAssessmentAsync(new EvaluationAuthorityAssessment
            {
                EvaluationPeriodId = periodId, EvaluationTargetId = targetId, Score = score, MaxScore = maxScore, Note = note,
                CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
            });
            if (EvaluationPeriodRules.HasResults((EvaluationPeriodStatus)period.Status))
                await MarkForRecalcAsync(periodId, "Management assessment changed", userId, now);
            return EvaluationOperationResult.Ok("Assessment saved.", targetId);
        }

        public async Task<EvaluationOperationResult> CalculateAsync(int periodId, string userId, DateTime now)
        {
            var period = await _periods.GetWithCriteriaAsync(periodId);
            if (period == null) return EvaluationOperationResult.Fail("Period not found.");
            var status = (EvaluationPeriodStatus)period.Status;
            bool canCalc = status == EvaluationPeriodStatus.Closed || status == EvaluationPeriodStatus.Processing ||
                           status == EvaluationPeriodStatus.Calculated || status == EvaluationPeriodStatus.Approved;
            if (!canCalc) return EvaluationOperationResult.Fail("Close the voting period before calculating results.");

            var targets = await _periods.GetTargetsAsync(periodId);
            if (targets.Count == 0) return EvaluationOperationResult.Fail("There are no evaluated members to score.");
            var criteria = period.Criteria?.ToList() ?? new List<EvaluationPeriodCriterion>();
            var groupWeights = period.GroupWeights?.ToList() ?? new List<EvaluationGroupWeight>();
            var scoreRows = await _ballots.GetScoreRowsAsync(periodId);

            var req = new ScoringRequest
            {
                Scores = scoreRows,
                Criteria = criteria.Select(c => new ScoringCriterion { PeriodCriterionId = c.Id, WeightPercent = c.WeightPercent, IsRequired = c.IsRequired }).ToList(),
                WeightedScoring = period.WeightedScoringEnabled,
                ScoringPolicy = period.ScoringPolicy,
                GroupWeights = groupWeights.Select(g => new ScoringGroupWeight { VoterGroup = g.VoterType, WeightPercent = g.WeightPercent }).ToList(),
                MinParticipationThreshold = period.MinParticipationThreshold,
                TargetTypes = targets.ToDictionary(t => t.Id, t => t.TargetType),
                TieBreakPolicy = period.TieBreakPolicy,
                AllTargetIds = targets.Select(t => t.Id).ToList()
            };
            var scored = _engine.Compute(req);

            // Attendance snapshots (present/working) when enabled.
            var attendanceSnapshots = new List<EvaluationAttendanceSnapshot>();
            var attendanceByTarget = new Dictionary<int, decimal>();
            if (period.AttendanceIntegrationEnabled)
            {
                var from = new DateTime(period.Year, period.Month, 1);
                var to = from.AddMonths(1).AddDays(-1);
                int workingDays = await _results.GetWorkingDaysAsync(from, to);
                var presentByMachine = await _results.GetPresentDayCountsByMachineUserAsync(from, to);
                var machineByEmp = await _results.GetEmployeeMachineUserIdsAsync(targets.Select(t => t.EmployeeId));

                foreach (var t in targets)
                {
                    machineByEmp.TryGetValue(t.EmployeeId, out var muid);
                    int present = (!string.IsNullOrEmpty(muid) && presentByMachine.TryGetValue(muid, out var p)) ? p : 0;
                    decimal percent = AttendanceScoreCalculator.Percent(present, workingDays);
                    decimal aScore = AttendanceScoreCalculator.Score(percent);
                    attendanceByTarget[t.Id] = aScore;
                    attendanceSnapshots.Add(new EvaluationAttendanceSnapshot
                    {
                        EvaluationPeriodId = periodId, EvaluationTargetId = t.Id, EmployeeId = t.EmployeeId,
                        WorkingDays = workingDays, PresentDays = Math.Min(present, workingDays),
                        AbsentDays = Math.Max(0, workingDays - present),
                        AttendancePercent = percent, AttendanceScore = aScore,
                        SourceFrom = from, SourceTo = to, GeneratedAt = now, NeedsRecalc = false,
                        CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
                    });
                }
            }

            // Management assessments, normalised to 0..10.
            var assessments = await _results.GetAuthorityAssessmentsAsync(periodId);
            var mgmtByTarget = assessments.ToDictionary(a => a.EvaluationTargetId,
                a => a.MaxScore > 0 ? Math.Round(a.Score / a.MaxScore * 10m, EvaluationScoringEngine.Scale, MidpointRounding.AwayFromZero) : 0m);

            // Combined score per target (optional) + re-rank by combined.
            var combinedByTarget = new Dictionary<int, decimal>();
            if (period.CombinedScoringEnabled)
            {
                foreach (var st in scored)
                {
                    decimal? att = attendanceByTarget.TryGetValue(st.TargetId, out var a) ? a : (decimal?)null;
                    decimal? mgmt = mgmtByTarget.TryGetValue(st.TargetId, out var m) ? m : (decimal?)null;
                    var combined = CombinedScoreCalculator.Combine(
                        st.VotingScore, period.VotingWeightPercent,
                        att, period.AttendanceWeightPercent,
                        mgmt, period.ManagementWeightPercent);
                    if (combined.HasValue) combinedByTarget[st.TargetId] = combined.Value;
                }
                _engine.AssignRanks(scored, req, t => combinedByTarget.TryGetValue(t.TargetId, out var c) ? c : 0m);
            }

            var results = scored.Select(st => new EvaluationMonthlyResult
            {
                EvaluationPeriodId = periodId,
                EvaluationTargetId = st.TargetId,
                VotingScore = st.VotingScore,
                AttendanceScore = attendanceByTarget.TryGetValue(st.TargetId, out var a) ? a : (decimal?)null,
                ManagementScore = mgmtByTarget.TryGetValue(st.TargetId, out var m) ? m : (decimal?)null,
                CombinedScore = combinedByTarget.TryGetValue(st.TargetId, out var c) ? c : (decimal?)null,
                ValidBallotCount = st.ValidBallotCount,
                StudentBallotCount = st.StudentBallotCount,
                TeacherBallotCount = st.TeacherBallotCount,
                EmployeeBallotCount = st.EmployeeBallotCount,
                MeetsParticipationThreshold = st.MeetsParticipationThreshold,
                Rank = st.Rank,
                CalculatedAt = now,
                CriterionScores = st.Criteria.Select(sc => new EvaluationMonthlyCriterionScore
                {
                    EvaluationPeriodCriterionId = sc.PeriodCriterionId,
                    AverageScore = sc.Average, WeightPercent = sc.WeightPercent, BallotCount = sc.BallotCount
                }).ToList()
            }).ToList();

            return await _results.ExecuteInTransactionAsync(async () =>
            {
                var tracked = await _periods.GetByIdForUpdateAsync(periodId);
                tracked.Status = (int)EvaluationPeriodStatus.Calculated;
                tracked.CalculatedAt = now;
                tracked.NeedsRecalc = false;
                tracked.EditedBy = userId; tracked.EditedAt = now;
                await _periods.SaveChangesAsync();

                if (period.AttendanceIntegrationEnabled)
                    await _results.ReplaceAttendanceSnapshotsAsync(periodId, attendanceSnapshots);
                await _results.ReplaceMonthlyResultsAsync(periodId, results);

                await _audit.AppendAsync(new EvaluationAuditLog
                {
                    EvaluationPeriodId = periodId, Action = "Calculate", EntityType = "Period", EntityId = periodId,
                    PerformedBy = userId, PerformedAt = now,
                    Details = $"{results.Count} results; {results.Count(r => r.MeetsParticipationThreshold)} qualifying"
                });
                return EvaluationOperationResult.Ok("Results calculated.", periodId);
            }, r => r.Succeeded);
        }

        public async Task<EvaluationOperationResult> ApproveAsync(int periodId, string userId, DateTime now)
        {
            var period = await _periods.GetByIdAsync(periodId);
            if (period == null) return EvaluationOperationResult.Fail("Period not found.");
            if (period.Status != (int)EvaluationPeriodStatus.Calculated)
                return EvaluationOperationResult.Fail("Only calculated results can be approved.");
            if (period.NeedsRecalc)
                return EvaluationOperationResult.Fail("Results need recalculation before approval.");

            var tracked = await _periods.GetByIdForUpdateAsync(periodId);
            tracked.Status = (int)EvaluationPeriodStatus.Approved;
            tracked.ApprovedAt = now; tracked.ApprovedBy = userId;
            tracked.EditedBy = userId; tracked.EditedAt = now;
            await _periods.SaveChangesAsync();
            await _audit.AppendAsync(new EvaluationAuditLog { EvaluationPeriodId = periodId, Action = "Approve", EntityType = "Period", EntityId = periodId, PerformedBy = userId, PerformedAt = now });
            return EvaluationOperationResult.Ok("Results approved.", periodId);
        }

        public async Task<EvaluationOperationResult> MarkForRecalcAsync(int periodId, string reason, string userId, DateTime now)
        {
            var tracked = await _periods.GetByIdForUpdateAsync(periodId);
            if (tracked == null) return EvaluationOperationResult.Fail("Period not found.");
            tracked.NeedsRecalc = true;
            tracked.EditedBy = userId; tracked.EditedAt = now;
            await _periods.SaveChangesAsync();
            await _results.MarkAttendanceSnapshotsForRecalcAsync(periodId);
            await _audit.AppendAsync(new EvaluationAuditLog { EvaluationPeriodId = periodId, Action = "MarkRecalc", EntityType = "Period", EntityId = periodId, PerformedBy = userId, PerformedAt = now, Details = reason });
            return EvaluationOperationResult.Ok("Marked for recalculation.", periodId);
        }

        public async Task<EvaluationOperationResult> AggregateYearAsync(int academicSessionId, int year, int scoreType, int aggregationPolicy, int tieBreakPolicy, string userId, DateTime now)
        {
            var rows = await _results.GetMonthlyScoreRowsForYearAsync(academicSessionId, year);
            if (rows.Count == 0) return EvaluationOperationResult.Fail("No monthly results found for that session and year.");
            var yearly = _yearly.Aggregate(academicSessionId, year, rows, aggregationPolicy, scoreType, tieBreakPolicy, now);
            await _results.ReplaceYearlyResultsAsync(academicSessionId, year, yearly);
            await _audit.AppendAsync(new EvaluationAuditLog { Action = "AggregateYear", EntityType = "Year", EntityId = year, PerformedBy = userId, PerformedAt = now, Details = $"session {academicSessionId}, {yearly.Count} rows" });
            return EvaluationOperationResult.Ok("Yearly results aggregated.", year);
        }
    }
}
