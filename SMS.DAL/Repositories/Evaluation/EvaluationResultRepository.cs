using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DB;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    public class EvaluationResultRepository : IEvaluationResultRepository
    {
        private readonly ApplicationDbContext _context;
        public EvaluationResultRepository(ApplicationDbContext context) { _context = context; }

        public Task<List<EvaluationMonthlyResult>> GetMonthlyResultsAsync(int periodId) =>
            _context.EvaluationMonthlyResults
                .Where(r => r.EvaluationPeriodId == periodId)
                .Include(r => r.EvaluationTarget)
                .OrderBy(r => r.Rank ?? int.MaxValue).ThenByDescending(r => r.VotingScore)
                .ToListAsync();

        public Task<EvaluationMonthlyResult> GetMonthlyResultWithCriteriaAsync(int periodId, int targetId) =>
            _context.EvaluationMonthlyResults
                .Include(r => r.CriterionScores)
                .Include(r => r.EvaluationTarget)
                .FirstOrDefaultAsync(r => r.EvaluationPeriodId == periodId && r.EvaluationTargetId == targetId);

        public async Task ReplaceMonthlyResultsAsync(int periodId, IEnumerable<EvaluationMonthlyResult> results)
        {
            var existing = await _context.EvaluationMonthlyResults
                .Where(r => r.EvaluationPeriodId == periodId).Select(r => r.Id).ToListAsync();
            if (existing.Count > 0)
            {
                var childScores = await _context.EvaluationMonthlyCriterionScores
                    .Where(s => existing.Contains(s.EvaluationMonthlyResultId)).ToListAsync();
                _context.EvaluationMonthlyCriterionScores.RemoveRange(childScores);
                var parents = await _context.EvaluationMonthlyResults
                    .Where(r => r.EvaluationPeriodId == periodId).ToListAsync();
                _context.EvaluationMonthlyResults.RemoveRange(parents);
                await _context.SaveChangesAsync();
            }
            await _context.EvaluationMonthlyResults.AddRangeAsync(results);
            await _context.SaveChangesAsync();
        }

        public Task<List<EvaluationAuthorityAssessment>> GetAuthorityAssessmentsAsync(int periodId) =>
            _context.EvaluationAuthorityAssessments.Where(a => a.EvaluationPeriodId == periodId).ToListAsync();

        public Task<EvaluationAuthorityAssessment> GetAuthorityAssessmentAsync(int periodId, int targetId) =>
            _context.EvaluationAuthorityAssessments.AsTracking()
                .FirstOrDefaultAsync(a => a.EvaluationPeriodId == periodId && a.EvaluationTargetId == targetId);

        public Task<List<EvaluationAttendanceSnapshot>> GetAttendanceSnapshotsAsync(int periodId) =>
            _context.EvaluationAttendanceSnapshots.Where(s => s.EvaluationPeriodId == periodId).ToListAsync();

        public async Task ReplaceAttendanceSnapshotsAsync(int periodId, IEnumerable<EvaluationAttendanceSnapshot> snapshots)
        {
            var old = await _context.EvaluationAttendanceSnapshots.Where(s => s.EvaluationPeriodId == periodId).ToListAsync();
            _context.EvaluationAttendanceSnapshots.RemoveRange(old);
            await _context.SaveChangesAsync();
            await _context.EvaluationAttendanceSnapshots.AddRangeAsync(snapshots);
            await _context.SaveChangesAsync();
        }

        public async Task MarkAttendanceSnapshotsForRecalcAsync(int periodId)
        {
            var snaps = await _context.EvaluationAttendanceSnapshots.AsTracking()
                .Where(s => s.EvaluationPeriodId == periodId).ToListAsync();
            foreach (var s in snaps) s.NeedsRecalc = true;
            await _context.SaveChangesAsync();
        }

        public Task<List<EvaluationMonthlyScoreRow>> GetMonthlyScoreRowsForYearAsync(int academicSessionId, int year) =>
            (from r in _context.EvaluationMonthlyResults
             join p in _context.EvaluationPeriods on r.EvaluationPeriodId equals p.Id
             join t in _context.EvaluationTargets on r.EvaluationTargetId equals t.Id
             where p.AcademicSessionId == academicSessionId && p.Year == year
             select new EvaluationMonthlyScoreRow
             {
                 Month = p.Month,
                 EmployeeId = t.EmployeeId,
                 TargetType = t.TargetType,
                 EmployeeNameSnapshot = t.EmployeeNameSnapshot,
                 DesignationSnapshot = t.DesignationSnapshot,
                 VotingScore = r.VotingScore,
                 CombinedScore = r.CombinedScore,
                 ValidBallotCount = r.ValidBallotCount,
                 MeetsParticipationThreshold = r.MeetsParticipationThreshold
             }).ToListAsync();

        public async Task ReplaceYearlyResultsAsync(int academicSessionId, int year, IEnumerable<EvaluationYearlyResult> results)
        {
            var old = await _context.EvaluationYearlyResults
                .Where(y => y.AcademicSessionId == academicSessionId && y.Year == year).ToListAsync();
            _context.EvaluationYearlyResults.RemoveRange(old);
            await _context.SaveChangesAsync();
            await _context.EvaluationYearlyResults.AddRangeAsync(results);
            await _context.SaveChangesAsync();
        }

        public Task<List<EvaluationYearlyResult>> GetYearlyResultsAsync(int academicSessionId, int year) =>
            _context.EvaluationYearlyResults
                .Where(y => y.AcademicSessionId == academicSessionId && y.Year == year)
                .OrderBy(y => y.ScoreType).ThenBy(y => y.Rank ?? int.MaxValue)
                .ToListAsync();

        /// <summary>
        /// Distinct punch-days per machine user id in the range. CardNo on the punch table is the PIN,
        /// which for employees equals Employee.MachineUserId (see AttendancePinMatcher).
        /// </summary>
        public async Task<Dictionary<string, int>> GetPresentDayCountsByMachineUserAsync(DateTime fromInclusive, DateTime toInclusive)
        {
            var toExclusive = toInclusive.Date.AddDays(1);
            // Pull (CardNo, date) pairs then count distinct days per card in memory: EF cannot translate
            // DISTINCT over a projected Date across both providers reliably.
            var rows = await _context.Tran_MachineRawPunch
                .Where(p => p.PunchDatetime >= fromInclusive.Date && p.PunchDatetime < toExclusive && p.CardNo != null)
                .Select(p => new { p.CardNo, p.PunchDatetime })
                .ToListAsync();
            return rows
                .GroupBy(r => r.CardNo)
                .ToDictionary(g => g.Key, g => g.Select(x => x.PunchDatetime.Date).Distinct().Count());
        }

        /// <summary>
        /// Calendar days in [from,to] minus any day covered by an OffDay holiday range. Weekly off days
        /// are only excluded when the school enters them as OffDays (EIMS stores no separate weekly-off
        /// calendar) — documented assumption.
        /// </summary>
        public async Task<int> GetWorkingDaysAsync(DateTime fromInclusive, DateTime toInclusive)
        {
            var from = fromInclusive.Date;
            var to = toInclusive.Date;
            if (to < from) return 0;

            var offRanges = await _context.OffDays
                .Where(o => o.OffDayStartingDate.Date <= to && o.OffDayEndDate.Date >= from)
                .Select(o => new { Start = o.OffDayStartingDate, End = o.OffDayEndDate })
                .ToListAsync();

            int working = 0;
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                bool isHoliday = offRanges.Any(r => d >= r.Start.Date && d <= r.End.Date);
                if (!isHoliday) working++;
            }
            return working;
        }

        public async Task<Dictionary<int, string>> GetEmployeeMachineUserIdsAsync(IEnumerable<int> employeeIds)
        {
            var ids = employeeIds.Distinct().ToList();
            return (await _context.Employee
                    .Where(e => ids.Contains(e.Id))
                    .Select(e => new { e.Id, e.MachineUserId })
                    .ToListAsync())
                .ToDictionary(x => x.Id, x => x.MachineUserId);
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await _context.Database.BeginTransactionAsync(isolationLevel);
                var result = await work();
                if (commit(result)) await tx.CommitAsync();
                else { await tx.RollbackAsync(); _context.ChangeTracker.Clear(); }
                return result;
            });
        }

        public async Task UpsertAuthorityAssessmentAsync(EvaluationAuthorityAssessment assessment)
        {
            var existing = await _context.EvaluationAuthorityAssessments.AsTracking()
                .FirstOrDefaultAsync(a => a.EvaluationPeriodId == assessment.EvaluationPeriodId && a.EvaluationTargetId == assessment.EvaluationTargetId);
            if (existing == null)
            {
                await _context.EvaluationAuthorityAssessments.AddAsync(assessment);
            }
            else
            {
                existing.Score = assessment.Score;
                existing.MaxScore = assessment.MaxScore;
                existing.Note = assessment.Note;
                existing.EditedBy = assessment.EditedBy;
                existing.EditedAt = assessment.EditedAt;
            }
            await _context.SaveChangesAsync();
        }
    }
}
