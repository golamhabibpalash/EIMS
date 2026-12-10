using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    /// <summary>
    /// Voting data access. The submit path writes the ledger row (voter-aware, unique-guarded) and
    /// the anonymous ballot + scores in ONE serializable transaction; the two are never read back
    /// together. Reads for scoring expose only the coarse voter group, never the voter.
    /// </summary>
    public interface IEvaluationBallotRepository
    {
        /// <summary>Target ids this voter has already balloted in the period (from the ledger).</summary>
        Task<HashSet<int>> GetCompletedTargetIdsAsync(int periodId, int voterTypeValue, int voterReferenceId);

        /// <summary>True if the voter already balloted this specific target (ledger lookup).</summary>
        Task<bool> HasVotedAsync(int periodId, int targetId, int voterTypeValue, int voterReferenceId);

        /// <summary>
        /// Atomically records the ledger entry and the anonymous ballot + scores. The ledger's unique
        /// index is the real duplicate/self guard; a violation surfaces as a DbUpdateException which
        /// the caller treats as "already voted". Returns the new ballot id.
        /// </summary>
        Task SubmitBallotAsync(EvaluationBallotLedger ledger, EvaluationBallot ballot);

        // Scoring reads (anonymous).
        Task<List<EvaluationScoreRow>> GetScoreRowsAsync(int periodId);
        Task<List<EvaluationBallotCountRow>> GetBallotCountsAsync(int periodId);

        /// <summary>Count of distinct voters who cast at least one ballot in the period (participation stat).</summary>
        Task<int> GetDistinctVoterCountAsync(int periodId);

        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);
    }
}
