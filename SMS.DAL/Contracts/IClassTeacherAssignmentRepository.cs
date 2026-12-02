using SMS.DAL.Contracts.Base;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    public interface IClassTeacherAssignmentRepository : IRepository<ClassTeacherAssignment>
    {
        /// <summary>Periods with names; filters are optional. <paramref name="currentOnly"/> = EndDate null.</summary>
        Task<List<ClassTeacherAssignmentInfo>> GetInfoAsync(bool currentOnly, int? classId = null, int? sectionId = null, int? employeeId = null);

        /// <summary>Current periods of one class (whole class and every section), tracked for closing.</summary>
        Task<List<ClassTeacherAssignment>> GetCurrentOfClassForUpdateAsync(int classId);

        Task<bool> ClassExistsAsync(int classId);
        Task<bool> SectionBelongsToClassAsync(int sectionId, int classId);
        Task<bool> EmployeeIsActiveAsync(int employeeId);

        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);

        /// <summary>Saves tracked closes plus <paramref name="adds"/>; throws (no swallowing) so the transaction rolls back.</summary>
        Task SaveChangesAsync(IEnumerable<ClassTeacherAssignment> adds);
    }
}
