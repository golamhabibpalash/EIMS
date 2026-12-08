using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using SMS.DAL.Contracts.Base;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    public interface IEvaluationTemplateRepository : IRepository<EvaluationTemplate>
    {
        Task<List<EvaluationTemplate>> GetTemplatesAsync(bool includeInactive);
        Task<EvaluationTemplate> GetTemplateWithCurrentVersionAsync(int templateId);
        Task<EvaluationTemplateVersion> GetVersionWithCriteriaAsync(int versionId);
        Task<EvaluationTemplateVersion> GetCurrentVersionAsync(int templateId);

        /// <summary>Current version of a template, tracked, for closing when cutting a new version.</summary>
        Task<EvaluationTemplateVersion> GetCurrentVersionForUpdateAsync(int templateId);
        Task<int> GetMaxVersionNumberAsync(int templateId);

        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);

        /// <summary>Saves whatever is tracked plus the given new rows; throws so a transaction rolls back.</summary>
        Task SaveChangesAsync();
        Task AddVersionAsync(EvaluationTemplateVersion version);
        Task AddCriteriaAsync(IEnumerable<EvaluationCriterion> criteria);
    }
}
