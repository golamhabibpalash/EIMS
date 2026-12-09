using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SMS.BLL.Contracts.Evaluation;
using SMS.DAL.Contracts.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation
{
    public class EvaluationTemplateManager : IEvaluationTemplateManager
    {
        private readonly IEvaluationTemplateRepository _templates;

        public EvaluationTemplateManager(IEvaluationTemplateRepository templates) { _templates = templates; }

        public Task<List<EvaluationTemplate>> GetTemplatesAsync(bool includeInactive) => _templates.GetTemplatesAsync(includeInactive);
        public Task<EvaluationTemplate> GetTemplateWithCurrentVersionAsync(int templateId) => _templates.GetTemplateWithCurrentVersionAsync(templateId);
        public Task<EvaluationTemplateVersion> GetCurrentVersionAsync(int templateId) => _templates.GetCurrentVersionAsync(templateId);
        public Task<EvaluationTemplateVersion> GetVersionWithCriteriaAsync(int versionId) => _templates.GetVersionWithCriteriaAsync(versionId);

        public async Task<EvaluationOperationResult> CreateTemplateAsync(string name, string description, int? targetType, string userId, DateTime now)
        {
            if (string.IsNullOrWhiteSpace(name)) return EvaluationOperationResult.Fail("Enter a template name.");

            var template = new EvaluationTemplate
            {
                Name = name.Trim(), Description = description, TargetType = targetType, Status = true,
                CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
            };
            if (!await _templates.AddAsync(template))
                return EvaluationOperationResult.Fail("Could not create the template.");

            // Open an empty version 1 so criteria can be added via SaveNewVersion.
            return await _templates.ExecuteInTransactionAsync(async () =>
            {
                await _templates.AddVersionAsync(new EvaluationTemplateVersion
                {
                    EvaluationTemplateId = template.Id, VersionNumber = 1, IsCurrent = true,
                    WeightedScoringEnabled = false, EffectiveFrom = now,
                    CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
                });
                await _templates.SaveChangesAsync();
                return EvaluationOperationResult.Ok("Template created.", template.Id);
            }, r => r.Succeeded);
        }

        public async Task<EvaluationOperationResult> SetTemplateStatusAsync(int templateId, bool active, string userId, DateTime now)
        {
            var template = await _templates.GetByIdAsync(templateId);
            if (template == null) return EvaluationOperationResult.Fail("Template not found.");
            template.Status = active;
            template.EditedBy = userId; template.EditedAt = now;
            return await _templates.UpdateAsync(template)
                ? EvaluationOperationResult.Ok(active ? "Template activated." : "Template deactivated.", templateId)
                : EvaluationOperationResult.Fail("Could not update the template.");
        }

        public async Task<EvaluationOperationResult> SaveNewVersionAsync(int templateId, bool weightedScoring, string notes, IList<EvaluationCriterion> criteria, string userId, DateTime now)
        {
            if (criteria == null || criteria.Count == 0) return EvaluationOperationResult.Fail("Add at least one criterion.");
            foreach (var c in criteria)
            {
                if (string.IsNullOrWhiteSpace(c.Name)) return EvaluationOperationResult.Fail("Every criterion needs a name.");
                if (c.MinScore < 0 || c.MaxScore <= c.MinScore) return EvaluationOperationResult.Fail($"Invalid score range for \"{c.Name}\".");
                if (!c.AppliesToTeachers && !c.AppliesToEmployees) return EvaluationOperationResult.Fail($"\"{c.Name}\" must apply to at least one evaluated-member type.");
                if (!c.AppliesToStudentVoters && !c.AppliesToTeacherVoters && !c.AppliesToEmployeeVoters) return EvaluationOperationResult.Fail($"\"{c.Name}\" must apply to at least one voter group.");
            }
            if (weightedScoring && !EvaluationPeriodRules.WeightsValid(true, criteria.Where(c => c.Status).Select(c => c.WeightPercent)))
                return EvaluationOperationResult.Fail("Criterion weights must total 100% when weighted scoring is enabled.");

            var template = await _templates.GetByIdAsync(templateId);
            if (template == null) return EvaluationOperationResult.Fail("Template not found.");

            int maxVersion = await _templates.GetMaxVersionNumberAsync(templateId);

            return await _templates.ExecuteInTransactionAsync(async () =>
            {
                var current = await _templates.GetCurrentVersionForUpdateAsync(templateId);
                if (current != null)
                {
                    current.IsCurrent = false;
                    current.EffectiveTo = now;
                    current.EditedBy = userId; current.EditedAt = now;
                    await _templates.SaveChangesAsync();
                }

                var version = new EvaluationTemplateVersion
                {
                    EvaluationTemplateId = templateId, VersionNumber = maxVersion + 1, IsCurrent = true,
                    WeightedScoringEnabled = weightedScoring, EffectiveFrom = now, Notes = notes,
                    CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
                };
                await _templates.AddVersionAsync(version);
                await _templates.SaveChangesAsync();

                int order = 0;
                var rows = criteria.Select(c => new EvaluationCriterion
                {
                    EvaluationTemplateVersionId = version.Id,
                    Name = c.Name.Trim(), Description = c.Description,
                    MinScore = c.MinScore, MaxScore = c.MaxScore, WeightPercent = c.WeightPercent,
                    AppliesToTeachers = c.AppliesToTeachers, AppliesToEmployees = c.AppliesToEmployees,
                    AppliesToStudentVoters = c.AppliesToStudentVoters, AppliesToTeacherVoters = c.AppliesToTeacherVoters,
                    AppliesToEmployeeVoters = c.AppliesToEmployeeVoters,
                    IsRequired = c.IsRequired, Status = c.Status, DisplayOrder = c.DisplayOrder != 0 ? c.DisplayOrder : ++order,
                    EffectiveFrom = now, CreatedBy = userId, CreatedAt = now, EditedBy = userId, EditedAt = now
                }).ToList();
                await _templates.AddCriteriaAsync(rows);
                await _templates.SaveChangesAsync();

                return EvaluationOperationResult.Ok("New template version saved.", version.Id);
            }, r => r.Succeeded);
        }
    }
}
