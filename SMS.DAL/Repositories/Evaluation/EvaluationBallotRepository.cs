using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DB;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    /// <summary>
    /// Voting data access. Not a Repository&lt;T&gt; because it spans the ledger, ballot and score
    /// tables and must keep them separable. Reads for scoring never project a voter reference.
    /// </summary>
    public class EvaluationBallotRepository : IEvaluationBallotRepository
    {
        private readonly ApplicationDbContext _context;
        public EvaluationBallotRepository(ApplicationDbContext context) { _context = context; }

        public async Task<HashSet<int>> GetCompletedTargetIdsAsync(int periodId, int voterTypeValue, int voterReferenceId)
        {
            var ids = await _context.EvaluationBallotLedger
                .Where(l => l.EvaluationPeriodId == periodId && l.VoterType == voterTypeValue && l.VoterReferenceId == voterReferenceId)
                .Select(l => l.EvaluationTargetId)
                .ToListAsync();
            return ids.ToHashSet();
        }

        public Task<bool> HasVotedAsync(int periodId, int targetId, int voterTypeValue, int voterReferenceId) =>
            _context.EvaluationBallotLedger.AnyAsync(l =>
                l.EvaluationPeriodId == periodId && l.EvaluationTargetId == targetId &&
                l.VoterType == voterTypeValue && l.VoterReferenceId == voterReferenceId);

        /// <summary>
        /// Writes the ledger entry and the anonymous ballot + scores in a single atomic SaveChanges.
        /// If the ledger's unique index (UX_EvaluationBallotLedger_OneVote) is violated — the voter
        /// already balloted this target — the whole save throws and nothing is inserted. The two rows
        /// are intentionally not linked; only their insertion is correlated in time.
        /// </summary>
        public async Task SubmitBallotAsync(EvaluationBallotLedger ledger, EvaluationBallot ballot)
        {
            await _context.EvaluationBallotLedger.AddAsync(ledger);
            await _context.EvaluationBallots.AddAsync(ballot);
            await _context.SaveChangesAsync();
        }

        public Task<List<EvaluationScoreRow>> GetScoreRowsAsync(int periodId) =>
            (from b in _context.EvaluationBallots
             where b.EvaluationPeriodId == periodId
             from s in _context.EvaluationBallotScores.Where(s => s.EvaluationBallotId == b.Id)
             select new EvaluationScoreRow
             {
                 EvaluationTargetId = b.EvaluationTargetId,
                 BallotId = b.Id,
                 VoterGroup = b.VoterGroup,
                 EvaluationPeriodCriterionId = s.EvaluationPeriodCriterionId,
                 Score = s.Score
             }).ToListAsync();

        public Task<List<EvaluationBallotCountRow>> GetBallotCountsAsync(int periodId) =>
            _context.EvaluationBallots
                .Where(b => b.EvaluationPeriodId == periodId)
                .GroupBy(b => new { b.EvaluationTargetId, b.VoterGroup })
                .Select(g => new EvaluationBallotCountRow
                {
                    EvaluationTargetId = g.Key.EvaluationTargetId,
                    VoterGroup = g.Key.VoterGroup,
                    BallotCount = g.Count()
                }).ToListAsync();

        public Task<int> GetDistinctVoterCountAsync(int periodId) =>
            _context.EvaluationBallotLedger
                .Where(l => l.EvaluationPeriodId == periodId)
                .Select(l => new { l.VoterType, l.VoterReferenceId })
                .Distinct()
                .CountAsync();

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await _context.Database.BeginTransactionAsync(isolationLevel);
                var result = await work();
                if (commit(result)) await tx.CommitAsync();
                else { await tx.RollbackAsync(); _context.ChangeTracker.Clear(); }
                return result;
            });
        }
    }
}
