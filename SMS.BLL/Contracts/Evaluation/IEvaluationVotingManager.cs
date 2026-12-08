using System;
using System.Threading.Tasks;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Contracts.Evaluation
{
    /// <summary>
    /// Voter-facing operations. A voter is identified by (userType 'e'/'s', referenceId). The voter's
    /// group and eligibility come from the period's frozen eligible-voter snapshot, not live records,
    /// so status changes after a period opens do not affect who may vote. No method ever returns any
    /// score of any target to a voter.
    /// </summary>
    public interface IEvaluationVotingManager
    {
        /// <summary>The single currently-open period a voter can act on, with per-target completed flags; null if none.</summary>
        Task<VoterPeriodView> GetCurrentForVoterAsync(char userType, int referenceId, DateTime now);

        /// <summary>The criteria to score for a target (shape only, no scores).</summary>
        Task<System.Collections.Generic.List<VoterCriterionView>> GetTargetCriteriaAsync(int periodId, int targetId, char userType, int referenceId);

        /// <summary>
        /// Validates eligibility, window, self-vote, duplicate and score ranges, then atomically records
        /// the ledger entry and the anonymous ballot. Returns Fail("already voted") on the unique-index
        /// race. Never reveals the stored score.
        /// </summary>
        Task<EvaluationOperationResult> SubmitAsync(BallotSubmission submission, char userType, int referenceId, DateTime now);
    }
}
