using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    public interface IEvaluationAuditRepository
    {
        Task AppendAsync(EvaluationAuditLog log);
        Task<List<EvaluationAuditLog>> GetForPeriodAsync(int periodId);
    }
}
