using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using SMS.DAL.Contracts.Base;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    public interface IEvaluationPeriodRepository : IRepository<EvaluationPeriod>
    {
        Task<List<EvaluationPeriod>> GetPeriodsAsync(int? academicSessionId, int? year, int? statusValue);
        Task<EvaluationPeriod> GetByIdForUpdateAsync(int periodId);
        Task<EvaluationPeriod> GetWithCriteriaAsync(int periodId);
        Task<List<EvaluationPeriodCriterion>> GetPeriodCriteriaAsync(int periodId);
        Task<List<EvaluationGroupWeight>> GetGroupWeightsAsync(int periodId);
        Task<List<EvaluationTarget>> GetTargetsAsync(int periodId);
        Task<List<EvaluationEligibleVoter>> GetEligibleVotersAsync(int periodId);

        /// <summary>True when a non-cancelled period already exists for the session/year/month.</summary>
        Task<bool> ActivePeriodExistsAsync(int academicSessionId, int year, int month, int? excludingPeriodId = null);

        // Directory reads from the existing Student/Employee tables for eligibility/target snapshots.
        // Teacher-vs-employee classification is decided by the caller (role lookup is a presentation
        // concern via UserManager), so it is not read here.
        Task<List<EvaluationDirectoryPerson>> GetActiveStudentsAsync();
        Task<List<EvaluationDirectoryPerson>> GetActiveEmployeesAsync();

        Task<bool> AcademicSessionExistsAsync(int academicSessionId);

        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);
        Task SaveChangesAsync();
        Task ReplaceSnapshotsAsync(int periodId,
            IEnumerable<EvaluationPeriodCriterion> criteria,
            IEnumerable<EvaluationGroupWeight> groupWeights,
            IEnumerable<EvaluationEligibleVoter> voters,
            IEnumerable<EvaluationTarget> targets);

        /// <summary>
        /// Refreshes only the voter and target snapshots, leaving the frozen criteria and group
        /// weights exactly as they are. Used when a period is Opened: the config is already frozen
        /// and must not be re-inserted (which would attempt to write explicit identity values).
        /// </summary>
        Task ReplaceVotersAndTargetsAsync(int periodId,
            IEnumerable<EvaluationEligibleVoter> voters,
            IEnumerable<EvaluationTarget> targets);
    }
}
