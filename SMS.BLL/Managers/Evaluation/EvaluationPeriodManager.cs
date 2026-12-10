using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Contracts.Evaluation;
using SMS.DAL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Managers.Evaluation
{
    /// <summary>
    /// Owns the period lifecycle and its frozen snapshots. Snapshots (criteria / eligible voters /
    /// targets / group weights) are rebuilt when a period is created or edited while still editable,
    /// and the eligibility + target lists are refreshed again the moment the period is Opened so they
    /// reflect active members at voting time. All multi-row writes run in a serializable transaction.
    /// </summary>
    public class EvaluationPeriodManager : IEvaluationPeriodManager
    {
        private readonly IEvaluationPeriodRepository _periods;
        private readonly IEvaluationTemplateRepository _templates;
        private readonly IEvaluationAuditRepository _audit;

        public EvaluationPeriodManager(IEvaluationPeriodRepository periods, IEvaluationTemplateRepository templates, IEvaluationAuditRepository audit)
        {
            _periods = periods;
            _templates = templates;
            _audit = audit;
        }

        public Task<List<EvaluationPeriod>> GetPeriodsAsync(int? academicSessionId, int? year, int? statusValue) =>
            _periods.GetPeriodsAsync(academicSessionId, year, statusValue);

        public Task<EvaluationPeriod> GetWithCriteriaAsync(int periodId) => _periods.GetWithCriteriaAsync(periodId);
        public Task<List<EvaluationTarget>> GetTargetsAsync(int periodId) => _periods.GetTargetsAsync(periodId);
        public Task<List<EvaluationEligibleVoter>> GetEligibleVotersAsync(int periodId) => _periods.GetEligibleVotersAsync(periodId);

        public async Task<EvaluationOperationResult> CreateAsync(EvaluationPeriodEditModel model, ISet<int> teacherEmployeeIds, string userId, DateTime now)
        {
            var validation = await ValidateAsync(model, isNew: true);
            if (validation != null) return validation;

            var version = await _templates.GetVersionWithCriteriaAsync(model.EvaluationTemplateVersionId);
            if (version == null) return EvaluationOperationResult.Fail("The selected template version was not found.");

            return await _periods.ExecuteInTransactionAsync(async () =>
            {
                if (await _periods.ActivePeriodExistsAsync(model.AcademicSessionId, model.Year, model.Month))
                    return EvaluationOperationResult.Fail("A period already exists for this session, year and month.");

                var period = NewPeriodFrom(model, version, userId, now);
                await _periods.AddAsync(period);           // base Add saves and assigns Id

                await BuildSnapshotsAsync(period, version, model, teacherEmployeeIds, now);
                await AuditAsync(period.Id, "Create", "Period", period.Id, userId, now, $"{model.Title}");
                return EvaluationOperationResult.Ok("Evaluation period created.", period.Id);
            }, r => r.Succeeded);
        }

        public async Task<EvaluationOperationResult> UpdateConfigAsync(EvaluationPeriodEditModel model, ISet<int> teacherEmployeeIds, string userId, DateTime now)
        {
            var existing = await _periods.GetByIdAsync(model.Id);
            if (existing == null) return EvaluationOperationResult.Fail("Period not found.");
            if (!EvaluationPeriodRules.IsEditableConfig((EvaluationPeriodStatus)existing.Status))
                return EvaluationOperationResult.Fail("Only draft or scheduled periods can be edited.");

            var validation = await ValidateAsync(model, isNew: false);
            if (validation != null) return validation;

            var version = await _templates.GetVersionWithCriteriaAsync(model.EvaluationTemplateVersionId);
            if (version == null) return EvaluationOperationResult.Fail("The selected template version was not found.");

            return await _periods.ExecuteInTransactionAsync(async () =>
            {
                if (await _periods.ActivePeriodExistsAsync(model.AcademicSessionId, model.Year, model.Month, excludingPeriodId: model.Id))
                    return EvaluationOperationResult.Fail("A period already exists for this session, year and month.");

                var period = await _periods.GetByIdForUpdateAsync(model.Id);
                ApplyModel(period, model, version, userId, now);
                await _periods.SaveChangesAsync();

                await BuildSnapshotsAsync(period, version, model, teacherEmployeeIds, now);
                await AuditAsync(period.Id, "Update", "Period", period.Id, userId, now, null);
                return EvaluationOperationResult.Ok("Evaluation period updated.", period.Id);
            }, r => r.Succeeded);
        }

        public async Task<EvaluationOperationResult> TransitionAsync(int periodId, int toStatusValue, ISet<int> teacherEmployeeIds, string userId, DateTime now)
        {
            var existing = await _periods.GetByIdAsync(periodId);
            if (existing == null) return EvaluationOperationResult.Fail("Period not found.");

            var from = (EvaluationPeriodStatus)existing.Status;
            var to = (EvaluationPeriodStatus)toStatusValue;
            if (!EvaluationPeriodRules.CanTransition(from, to))
                return EvaluationOperationResult.Fail($"Cannot move an evaluation from {from} to {to}.");

            return await _periods.ExecuteInTransactionAsync(async () =>
            {
                var period = await _periods.GetByIdForUpdateAsync(periodId);

                if (to == EvaluationPeriodStatus.Open)
                {
                    // Re-freeze eligibility + targets at the moment voting opens.
                    var version = await _templates.GetVersionWithCriteriaAsync(period.EvaluationTemplateVersionId);
                    var model = ModelFrom(period);
                    await BuildSnapshotsAsync(period, version, model, teacherEmployeeIds, now, criteriaAlreadyFrozen: true);

                    if (!(await _periods.GetTargetsAsync(period.Id)).Any())
                        return EvaluationOperationResult.Fail("There are no evaluated members for this period.");
                    if (!(await _periods.GetEligibleVotersAsync(period.Id)).Any())
                        return EvaluationOperationResult.Fail("There are no eligible voters for this period.");
                }

                period.Status = toStatusValue;
                if (to == EvaluationPeriodStatus.Cancelled) period.NeedsRecalc = false;
                period.EditedBy = userId;
                period.EditedAt = now;
                await _periods.SaveChangesAsync();

                await AuditAsync(period.Id, "Transition", "Period", period.Id, userId, now, $"{from} -> {to}");
                return EvaluationOperationResult.Ok($"Evaluation moved to {to}.", period.Id);
            }, r => r.Succeeded);
        }

        // ---- helpers ---------------------------------------------------------

        private async Task<EvaluationOperationResult> ValidateAsync(EvaluationPeriodEditModel m, bool isNew)
        {
            if (string.IsNullOrWhiteSpace(m.Title)) return EvaluationOperationResult.Fail("Enter a title.");
            if (m.Month < 1 || m.Month > 12) return EvaluationOperationResult.Fail("Month must be between 1 and 12.");
            if (m.Year < 2000 || m.Year > 2100) return EvaluationOperationResult.Fail("Enter a valid year.");
            if (m.VotingClosesAt <= m.VotingOpensAt) return EvaluationOperationResult.Fail("Voting close time must be after the open time.");
            if (!m.IncludeTeacherTargets && !m.IncludeEmployeeTargets) return EvaluationOperationResult.Fail("Select at least one evaluated-member type.");
            if (!m.EligibleStudentVoters && !m.EligibleTeacherVoters && !m.EligibleEmployeeVoters) return EvaluationOperationResult.Fail("Select at least one voter group.");
            if (!await _periods.AcademicSessionExistsAsync(m.AcademicSessionId)) return EvaluationOperationResult.Fail("Select a valid academic session.");

            if (m.ScoringPolicy == (int)EvaluationScoringPolicy.VoterGroupWeighted)
            {
                var applicable = ApplicableGroupWeights(m).Select(kv => kv.Value);
                if (!EvaluationPeriodRules.GroupWeightsValid(m.ScoringPolicy, applicable))
                    return EvaluationOperationResult.Fail("Voter-group weights must total 100%.");
            }
            if (m.CombinedScoringEnabled)
            {
                decimal sum = m.VotingWeightPercent + m.AttendanceWeightPercent + m.ManagementWeightPercent;
                if (sum < 99.99m || sum > 100.01m) return EvaluationOperationResult.Fail("Combined-score weights (voting + attendance + management) must total 100%.");
            }
            return null;
        }

        private static Dictionary<int, decimal> ApplicableGroupWeights(EvaluationPeriodEditModel m)
        {
            var d = new Dictionary<int, decimal>();
            if (m.EligibleStudentVoters && m.GroupWeights.TryGetValue((int)EvaluationVoterType.Student, out var s)) d[(int)EvaluationVoterType.Student] = s;
            if (m.EligibleTeacherVoters && m.GroupWeights.TryGetValue((int)EvaluationVoterType.Teacher, out var t)) d[(int)EvaluationVoterType.Teacher] = t;
            if (m.EligibleEmployeeVoters && m.GroupWeights.TryGetValue((int)EvaluationVoterType.Employee, out var e)) d[(int)EvaluationVoterType.Employee] = e;
            return d;
        }

        private static EvaluationPeriod NewPeriodFrom(EvaluationPeriodEditModel m, EvaluationTemplateVersion version, string userId, DateTime now)
        {
            var p = new EvaluationPeriod { CreatedBy = userId, CreatedAt = now, Status = (int)EvaluationPeriodStatus.Draft };
            ApplyModel(p, m, version, userId, now);
            return p;
        }

        private static void ApplyModel(EvaluationPeriod p, EvaluationPeriodEditModel m, EvaluationTemplateVersion version, string userId, DateTime now)
        {
            p.AcademicSessionId = m.AcademicSessionId;
            p.Year = m.Year; p.Month = m.Month;
            p.Title = m.Title?.Trim(); p.Description = m.Description;
            p.StartDate = m.StartDate; p.EndDate = m.EndDate;
            p.VotingOpensAt = m.VotingOpensAt; p.VotingClosesAt = m.VotingClosesAt;
            p.EvaluationTemplateId = m.EvaluationTemplateId;
            p.EvaluationTemplateVersionId = m.EvaluationTemplateVersionId;
            p.ScoringPolicy = m.ScoringPolicy;
            p.WeightedScoringEnabled = version.WeightedScoringEnabled;
            p.MinParticipationThreshold = Math.Max(0, m.MinParticipationThreshold);
            p.EligibleStudentVoters = m.EligibleStudentVoters;
            p.EligibleTeacherVoters = m.EligibleTeacherVoters;
            p.EligibleEmployeeVoters = m.EligibleEmployeeVoters;
            p.IncludeTeacherTargets = m.IncludeTeacherTargets;
            p.IncludeEmployeeTargets = m.IncludeEmployeeTargets;
            p.AttendanceIntegrationEnabled = m.AttendanceIntegrationEnabled;
            p.CombinedScoringEnabled = m.CombinedScoringEnabled;
            p.VotingWeightPercent = m.VotingWeightPercent;
            p.AttendanceWeightPercent = m.AttendanceWeightPercent;
            p.ManagementWeightPercent = m.ManagementWeightPercent;
            p.YearlyAggregationPolicy = m.YearlyAggregationPolicy;
            p.TieBreakPolicy = m.TieBreakPolicy;
            p.EditedBy = userId; p.EditedAt = now;
        }

        private static EvaluationPeriodEditModel ModelFrom(EvaluationPeriod p)
        {
            var m = new EvaluationPeriodEditModel
            {
                Id = p.Id, AcademicSessionId = p.AcademicSessionId, Year = p.Year, Month = p.Month,
                EligibleStudentVoters = p.EligibleStudentVoters, EligibleTeacherVoters = p.EligibleTeacherVoters,
                EligibleEmployeeVoters = p.EligibleEmployeeVoters, IncludeTeacherTargets = p.IncludeTeacherTargets,
                IncludeEmployeeTargets = p.IncludeEmployeeTargets, ScoringPolicy = p.ScoringPolicy
            };
            return m;
        }

        /// <summary>
        /// Rebuilds the period's frozen snapshots. Criteria are copied from the template version
        /// unless already frozen (on Open we keep the criteria fixed and only refresh voters/targets).
        /// </summary>
        private async Task BuildSnapshotsAsync(EvaluationPeriod period, EvaluationTemplateVersion version,
            EvaluationPeriodEditModel model, ISet<int> teacherEmployeeIds, DateTime now, bool criteriaAlreadyFrozen = false)
        {
            var voters = new List<EvaluationEligibleVoter>();
            if (period.EligibleStudentVoters)
                foreach (var s in await _periods.GetActiveStudentsAsync())
                    voters.Add(new EvaluationEligibleVoter { EvaluationPeriodId = period.Id, VoterType = (int)EvaluationVoterType.Student, VoterReferenceId = s.ReferenceId, DisplayName = s.Name, IsEligible = true, SnapshotAt = now });

            var activeEmployees = await _periods.GetActiveEmployeesAsync();
            foreach (var e in activeEmployees)
            {
                bool isTeacher = teacherEmployeeIds != null && teacherEmployeeIds.Contains(e.ReferenceId);
                if (isTeacher && period.EligibleTeacherVoters)
                    voters.Add(new EvaluationEligibleVoter { EvaluationPeriodId = period.Id, VoterType = (int)EvaluationVoterType.Teacher, VoterReferenceId = e.ReferenceId, DisplayName = e.Name, IsEligible = true, SnapshotAt = now });
                else if (!isTeacher && period.EligibleEmployeeVoters)
                    voters.Add(new EvaluationEligibleVoter { EvaluationPeriodId = period.Id, VoterType = (int)EvaluationVoterType.Employee, VoterReferenceId = e.ReferenceId, DisplayName = e.Name, IsEligible = true, SnapshotAt = now });
            }

            var targets = new List<EvaluationTarget>();
            foreach (var e in activeEmployees)
            {
                bool isTeacher = teacherEmployeeIds != null && teacherEmployeeIds.Contains(e.ReferenceId);
                if (isTeacher && !period.IncludeTeacherTargets) continue;
                if (!isTeacher && !period.IncludeEmployeeTargets) continue;
                targets.Add(new EvaluationTarget
                {
                    EvaluationPeriodId = period.Id, EmployeeId = e.ReferenceId,
                    TargetType = isTeacher ? (int)EvaluationTargetType.Teacher : (int)EvaluationTargetType.Employee,
                    EmployeeNameSnapshot = e.Name, EmployeeNameBanglaSnapshot = e.NameBangla,
                    DesignationSnapshot = e.Designation, EmployeeTypeSnapshot = e.EmployeeType,
                    PhotoSnapshot = e.Photo, IsActiveSnapshot = true, SnapshotAt = now
                });
            }

            // On Open the criteria and group weights are already frozen: keep them exactly as they
            // are and only refresh the voter/target lists against members active at voting time.
            // Re-inserting the existing criteria would try to write their identity Ids explicitly,
            // which fails under SQL Server (IDENTITY_INSERT OFF) and breaks the whole transition.
            if (criteriaAlreadyFrozen)
            {
                await _periods.ReplaceVotersAndTargetsAsync(period.Id, voters, targets);
                return;
            }

            var criteria = (version?.Criteria ?? new List<EvaluationCriterion>())
                .Where(c => c.Status)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new EvaluationPeriodCriterion
                {
                    EvaluationPeriodId = period.Id,
                    SourceCriterionId = c.Id,
                    Name = c.Name, Description = c.Description,
                    MinScore = c.MinScore, MaxScore = c.MaxScore, WeightPercent = c.WeightPercent,
                    AppliesToTeachers = c.AppliesToTeachers, AppliesToEmployees = c.AppliesToEmployees,
                    AppliesToStudentVoters = c.AppliesToStudentVoters, AppliesToTeacherVoters = c.AppliesToTeacherVoters,
                    AppliesToEmployeeVoters = c.AppliesToEmployeeVoters,
                    IsRequired = c.IsRequired, DisplayOrder = c.DisplayOrder,
                    CreatedBy = period.CreatedBy, CreatedAt = now, EditedBy = period.EditedBy, EditedAt = now
                }).ToList();

            var groupWeights = ApplicableGroupWeights(model).Select(kv => new EvaluationGroupWeight
            {
                EvaluationPeriodId = period.Id, VoterType = kv.Key, WeightPercent = kv.Value,
                CreatedBy = period.CreatedBy, CreatedAt = now, EditedBy = period.EditedBy, EditedAt = now
            }).ToList();

            await _periods.ReplaceSnapshotsAsync(period.Id, criteria, groupWeights, voters, targets);
        }

        private Task AuditAsync(int periodId, string action, string entityType, int? entityId, string userId, DateTime now, string details) =>
            _audit.AppendAsync(new EvaluationAuditLog
            {
                EvaluationPeriodId = periodId, Action = action, EntityType = entityType, EntityId = entityId,
                PerformedBy = userId, PerformedAt = now, Details = details
            });
    }
}
