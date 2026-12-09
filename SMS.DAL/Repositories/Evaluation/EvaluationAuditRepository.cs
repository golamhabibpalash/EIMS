using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DB;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    public class EvaluationAuditRepository : IEvaluationAuditRepository
    {
        private readonly ApplicationDbContext _context;
        public EvaluationAuditRepository(ApplicationDbContext context) { _context = context; }

        public async Task AppendAsync(EvaluationAuditLog log)
        {
            await _context.EvaluationAuditLogs.AddAsync(log);
            await _context.SaveChangesAsync();
        }

        public Task<List<EvaluationAuditLog>> GetForPeriodAsync(int periodId) =>
            _context.EvaluationAuditLogs
                .Where(l => l.EvaluationPeriodId == periodId)
                .OrderByDescending(l => l.PerformedAt).ThenByDescending(l => l.Id)
                .ToListAsync();
    }
}
