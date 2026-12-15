using SMS.DAL.Contracts.Base;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    public interface IExamResultRepository:IRepository<ExamResult>
    {
        Task<List<ExamResult>> GetExamResultsByExamGroupNClassId(int examGroupId, int classId);
        bool IsResultProcessedAsync(int examGroupId, int classId);
        Task<Dictionary<(int ExamGroupId, int ClassId), bool>> GetResultProcessedStatusBulkAsync(IEnumerable<(int ExamGroupId, int ClassId)> examGroupAndClassPairs);
        Task<bool> DeleteByGroupAndClassAsync(int groupId, int classId);
        /// <summary>
        /// Classes of an exam group whose result has been processed, each with whether it is out of
        /// date: an exam of that class was added or edited, or a mark entered or changed, after processing.
        /// </summary>
        Task<Dictionary<int, bool>> GetProcessedResultStatusAsync(int examGroupId);
    }
}
