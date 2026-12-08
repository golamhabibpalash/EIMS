using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    public interface IEvaluationResultRepository
    {
        // Monthly results (replaced wholesale on each (re)calculation).
        Task<List<EvaluationMonthlyResult>> GetMonthlyResultsAsync(int periodId);
        Task<EvaluationMonthlyResult> GetMonthlyResultWithCriteriaAsync(int periodId, int targetId);
        Task ReplaceMonthlyResultsAsync(int periodId, IEnumerable<EvaluationMonthlyResult> results);

        // Authority assessments + attendance snapshots.
        Task<List<EvaluationAuthorityAssessment>> GetAuthorityAssessmentsAsync(int periodId);
        Task<EvaluationAuthorityAssessment> GetAuthorityAssessmentAsync(int periodId, int targetId);
        Task<List<EvaluationAttendanceSnapshot>> GetAttendanceSnapshotsAsync(int periodId);
        Task ReplaceAttendanceSnapshotsAsync(int periodId, IEnumerable<EvaluationAttendanceSnapshot> snapshots);
        Task MarkAttendanceSnapshotsForRecalcAsync(int periodId);

        // Yearly aggregation.
        Task<List<EvaluationMonthlyScoreRow>> GetMonthlyScoreRowsForYearAsync(int academicSessionId, int year);
        Task ReplaceYearlyResultsAsync(int academicSessionId, int year, IEnumerable<EvaluationYearlyResult> results);
        Task<List<EvaluationYearlyResult>> GetYearlyResultsAsync(int academicSessionId, int year);

        // Attendance source: machine punch day-counts per machine user id over a date range.
        Task<Dictionary<string, int>> GetPresentDayCountsByMachineUserAsync(DateTime fromInclusive, DateTime toInclusive);

        /// <summary>Calendar days in the range minus full-day holidays (OffDay) and weekly off days.</summary>
        Task<int> GetWorkingDaysAsync(DateTime fromInclusive, DateTime toInclusive);

        /// <summary>Employee.Id -> MachineUserId for the given employees (for matching punches).</summary>
        Task<Dictionary<int, string>> GetEmployeeMachineUserIdsAsync(IEnumerable<int> employeeIds);

        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);
        Task UpsertAuthorityAssessmentAsync(EvaluationAuthorityAssessment assessment);
    }
}
