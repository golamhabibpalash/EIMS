using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    public class EvaluationTemplateRepository : Repository<EvaluationTemplate>, IEvaluationTemplateRepository
    {
        public EvaluationTemplateRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<EvaluationTemplate>> GetTemplatesAsync(bool includeInactive) =>
            _context.EvaluationTemplates
                .Where(t => includeInactive || t.Status)
                .OrderBy(t => t.DisplayOrder).ThenBy(t => t.Name)
                .ToListAsync();

        public Task<EvaluationTemplate> GetTemplateWithCurrentVersionAsync(int templateId) =>
            _context.EvaluationTemplates
                .Include(t => t.Versions.Where(v => v.IsCurrent)).ThenInclude(v => v.Criteria)
                .FirstOrDefaultAsync(t => t.Id == templateId);

        public Task<EvaluationTemplateVersion> GetVersionWithCriteriaAsync(int versionId) =>
            _context.EvaluationTemplateVersions
                .Include(v => v.Criteria.OrderBy(c => c.DisplayOrder))
                .Include(v => v.EvaluationTemplate)
                .FirstOrDefaultAsync(v => v.Id == versionId);

        public Task<EvaluationTemplateVersion> GetCurrentVersionAsync(int templateId) =>
            _context.EvaluationTemplateVersions
                .Include(v => v.Criteria.OrderBy(c => c.DisplayOrder))
                .FirstOrDefaultAsync(v => v.EvaluationTemplateId == templateId && v.IsCurrent);

        public Task<EvaluationTemplateVersion> GetCurrentVersionForUpdateAsync(int templateId) =>
            _context.EvaluationTemplateVersions.AsTracking()
                .FirstOrDefaultAsync(v => v.EvaluationTemplateId == templateId && v.IsCurrent);

        public async Task<int> GetMaxVersionNumberAsync(int templateId)
        {
            var any = await _context.EvaluationTemplateVersions
                .Where(v => v.EvaluationTemplateId == templateId)
                .Select(v => (int?)v.VersionNumber).MaxAsync();
            return any ?? 0;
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

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        public async Task AddVersionAsync(EvaluationTemplateVersion version)
        {
            await _context.EvaluationTemplateVersions.AddAsync(version);
        }

        public async Task AddCriteriaAsync(IEnumerable<EvaluationCriterion> criteria)
        {
            await _context.EvaluationCriteria.AddRangeAsync(criteria);
        }
    }
}
