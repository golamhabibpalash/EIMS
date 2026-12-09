using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Contracts.Evaluation
{
    public interface IEvaluationTemplateManager
    {
        Task<List<EvaluationTemplate>> GetTemplatesAsync(bool includeInactive);
        Task<EvaluationTemplate> GetTemplateWithCurrentVersionAsync(int templateId);
        Task<EvaluationTemplateVersion> GetCurrentVersionAsync(int templateId);
        Task<EvaluationTemplateVersion> GetVersionWithCriteriaAsync(int versionId);

        Task<EvaluationOperationResult> CreateTemplateAsync(string name, string description, int? targetType, string userId, DateTime now);
        Task<EvaluationOperationResult> SetTemplateStatusAsync(int templateId, bool active, string userId, DateTime now);

        /// <summary>
        /// Cuts a new current version with the supplied criteria: the current version is closed and a
        /// new one opened (never edited in place), so periods pointing at the old version are untouched.
        /// Validates criterion weights total 100% when weighted scoring is enabled.
        /// </summary>
        Task<EvaluationOperationResult> SaveNewVersionAsync(int templateId, bool weightedScoring, string notes, IList<EvaluationCriterion> criteria, string userId, DateTime now);
    }
}
