using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Contracts.Evaluation
{
    public interface IEvaluationResultManager
    {
        Task<List<EvaluationMonthlyResult>> GetMonthlyResultsAsync(int periodId);
        Task<EvaluationMonthlyResult> GetMonthlyResultDetailAsync(int periodId, int targetId);
        Task<List<EvaluationYearlyResult>> GetYearlyResultsAsync(int academicSessionId, int year);
        Task<List<EvaluationAttendanceSnapshot>> GetAttendanceSnapshotsAsync(int periodId);
        Task<List<EvaluationAuthorityAssessment>> GetAuthorityAssessmentsAsync(int periodId);

        /// <summary>Records/updates a management assessment for a target (only while the period has not been approved).</summary>
        Task<EvaluationOperationResult> SaveAuthorityAssessmentAsync(int periodId, int targetId, decimal score, decimal maxScore, string note, string userId, DateTime now);

        /// <summary>
        /// Computes monthly results from the anonymous ballots (+ attendance + management when enabled),
        /// writes the frozen results and criterion breakdowns, and moves the period to Calculated.
        /// Idempotent: re-running replaces the previous calculation.
        /// </summary>
        Task<EvaluationOperationResult> CalculateAsync(int periodId, string userId, DateTime now);

        Task<EvaluationOperationResult> ApproveAsync(int periodId, string userId, DateTime now);

        /// <summary>Flags a calculated/approved period for recalculation (e.g. after an attendance correction).</summary>
        Task<EvaluationOperationResult> MarkForRecalcAsync(int periodId, string reason, string userId, DateTime now);

        Task<EvaluationOperationResult> AggregateYearAsync(int academicSessionId, int year, int scoreType, int aggregationPolicy, int tieBreakPolicy, string userId, DateTime now);
    }
}
