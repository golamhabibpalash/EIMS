using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    public class EvaluationPeriodRepository : Repository<EvaluationPeriod>, IEvaluationPeriodRepository
    {
        public EvaluationPeriodRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<EvaluationPeriod>> GetPeriodsAsync(int? academicSessionId, int? year, int? statusValue)
        {
            var q = _context.EvaluationPeriods.Include(p => p.AcademicSession).AsQueryable();
            if (academicSessionId.HasValue) q = q.Where(p => p.AcademicSessionId == academicSessionId.Value);
            if (year.HasValue) q = q.Where(p => p.Year == year.Value);
            if (statusValue.HasValue) q = q.Where(p => p.Status == statusValue.Value);
            return q.OrderByDescending(p => p.Year).ThenByDescending(p => p.Month).ThenByDescending(p => p.Id).ToListAsync();
        }

        public Task<EvaluationPeriod> GetByIdForUpdateAsync(int periodId) =>
            _context.EvaluationPeriods.AsTracking().FirstOrDefaultAsync(p => p.Id == periodId);

        public Task<EvaluationPeriod> GetWithCriteriaAsync(int periodId) =>
            _context.EvaluationPeriods
                .Include(p => p.AcademicSession)
                .Include(p => p.Criteria.OrderBy(c => c.DisplayOrder))
                .Include(p => p.GroupWeights)
                .FirstOrDefaultAsync(p => p.Id == periodId);

        public Task<List<EvaluationPeriodCriterion>> GetPeriodCriteriaAsync(int periodId) =>
            _context.EvaluationPeriodCriteria.Where(c => c.EvaluationPeriodId == periodId)
                .OrderBy(c => c.DisplayOrder).ToListAsync();

        public Task<List<EvaluationGroupWeight>> GetGroupWeightsAsync(int periodId) =>
            _context.EvaluationGroupWeights.Where(g => g.EvaluationPeriodId == periodId).ToListAsync();

        public Task<List<EvaluationTarget>> GetTargetsAsync(int periodId) =>
            _context.EvaluationTargets.Where(t => t.EvaluationPeriodId == periodId)
                .OrderBy(t => t.EmployeeNameSnapshot).ToListAsync();

        public Task<List<EvaluationEligibleVoter>> GetEligibleVotersAsync(int periodId) =>
            _context.EvaluationEligibleVoters.Where(v => v.EvaluationPeriodId == periodId).ToListAsync();

        public Task<bool> ActivePeriodExistsAsync(int academicSessionId, int year, int month, int? excludingPeriodId = null) =>
            _context.EvaluationPeriods.AnyAsync(p =>
                p.AcademicSessionId == academicSessionId && p.Year == year && p.Month == month &&
                p.Status != (int)EvaluationPeriodStatus.Cancelled &&
                (!excludingPeriodId.HasValue || p.Id != excludingPeriodId.Value));

        public Task<List<EvaluationDirectoryPerson>> GetActiveStudentsAsync() =>
            _context.Student.Where(s => s.Status)
                .Select(s => new EvaluationDirectoryPerson
                {
                    ReferenceId = s.Id,
                    VoterOrTargetTypeValue = (int)EvaluationVoterType.Student,
                    Name = s.Name,
                    NameBangla = s.NameBangla,
                    Photo = s.Photo,
                    MachineUserId = s.MachineUserId,
                    Active = true
                }).ToListAsync();

        public Task<List<EvaluationDirectoryPerson>> GetActiveEmployeesAsync() =>
            _context.Employee.Where(e => e.Status)
                .Select(e => new EvaluationDirectoryPerson
                {
                    ReferenceId = e.Id,
                    Name = e.EmployeeName,
                    NameBangla = e.EmployeeNameBangla,
                    Designation = e.Designation.DesignationName,
                    EmployeeType = e.EmpType.Name,
                    Photo = e.Image,
                    MachineUserId = e.MachineUserId,
                    Active = true
                }).ToListAsync();

        public Task<bool> AcademicSessionExistsAsync(int academicSessionId) =>
            _context.AcademicSession.AnyAsync(s => s.Id == academicSessionId);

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

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        /// <summary>
        /// Rebuilds a period's frozen snapshots (criteria, group weights, eligible voters, targets).
        /// Called only while the period is still Draft/Scheduled, inside the caller's transaction.
        /// </summary>
        public async Task ReplaceSnapshotsAsync(int periodId,
            IEnumerable<EvaluationPeriodCriterion> criteria,
            IEnumerable<EvaluationGroupWeight> groupWeights,
            IEnumerable<EvaluationEligibleVoter> voters,
            IEnumerable<EvaluationTarget> targets)
        {
            var oldCriteria = await _context.EvaluationPeriodCriteria.Where(c => c.EvaluationPeriodId == periodId).ToListAsync();
            var oldWeights = await _context.EvaluationGroupWeights.Where(g => g.EvaluationPeriodId == periodId).ToListAsync();
            var oldVoters = await _context.EvaluationEligibleVoters.Where(v => v.EvaluationPeriodId == periodId).ToListAsync();
            var oldTargets = await _context.EvaluationTargets.Where(t => t.EvaluationPeriodId == periodId).ToListAsync();

            _context.EvaluationPeriodCriteria.RemoveRange(oldCriteria);
            _context.EvaluationGroupWeights.RemoveRange(oldWeights);
            _context.EvaluationEligibleVoters.RemoveRange(oldVoters);
            _context.EvaluationTargets.RemoveRange(oldTargets);
            await _context.SaveChangesAsync();

            await _context.EvaluationPeriodCriteria.AddRangeAsync(criteria);
            await _context.EvaluationGroupWeights.AddRangeAsync(groupWeights);
            await _context.EvaluationEligibleVoters.AddRangeAsync(voters);
            await _context.EvaluationTargets.AddRangeAsync(targets);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Refreshes only the voter and target snapshots for a period, leaving its frozen criteria
        /// and group weights untouched. Called on Open (inside the caller's transaction), where the
        /// criteria are already persisted and re-inserting them would try to write explicit identity
        /// values (fails under SQL Server's IDENTITY_INSERT OFF).
        /// </summary>
        public async Task ReplaceVotersAndTargetsAsync(int periodId,
            IEnumerable<EvaluationEligibleVoter> voters,
            IEnumerable<EvaluationTarget> targets)
        {
            var oldVoters = await _context.EvaluationEligibleVoters.Where(v => v.EvaluationPeriodId == periodId).ToListAsync();
            var oldTargets = await _context.EvaluationTargets.Where(t => t.EvaluationPeriodId == periodId).ToListAsync();

            _context.EvaluationEligibleVoters.RemoveRange(oldVoters);
            _context.EvaluationTargets.RemoveRange(oldTargets);
            await _context.SaveChangesAsync();

            await _context.EvaluationEligibleVoters.AddRangeAsync(voters);
            await _context.EvaluationTargets.AddRangeAsync(targets);
            await _context.SaveChangesAsync();
        }
    }
}
