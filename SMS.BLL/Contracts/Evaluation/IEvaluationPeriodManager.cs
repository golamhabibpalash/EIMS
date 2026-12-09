using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Contracts.Evaluation
{
    public interface IEvaluationPeriodManager
    {
        Task<List<EvaluationPeriod>> GetPeriodsAsync(int? academicSessionId, int? year, int? statusValue);
        Task<EvaluationPeriod> GetWithCriteriaAsync(int periodId);
        Task<List<EvaluationTarget>> GetTargetsAsync(int periodId);
        Task<List<EvaluationEligibleVoter>> GetEligibleVotersAsync(int periodId);

        /// <summary>
        /// Creates a Draft period and freezes its criteria snapshot from the chosen template version,
        /// its voter-group weights, and (as a first cut) its eligible voters and targets.
        /// <paramref name="teacherEmployeeIds"/> classifies which employees are Teachers (role lookup
        /// is done by the caller via UserManager).
        /// </summary>
        Task<EvaluationOperationResult> CreateAsync(EvaluationPeriodEditModel model, ISet<int> teacherEmployeeIds, string userId, DateTime now);

        Task<EvaluationOperationResult> UpdateConfigAsync(EvaluationPeriodEditModel model, ISet<int> teacherEmployeeIds, string userId, DateTime now);

        /// <summary>Applies a status transition if legal; rebuilds the eligibility/target snapshot when opening.</summary>
        Task<EvaluationOperationResult> TransitionAsync(int periodId, int toStatusValue, ISet<int> teacherEmployeeIds, string userId, DateTime now);
    }
}
