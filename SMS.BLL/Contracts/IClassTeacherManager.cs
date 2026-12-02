using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>Class / section teacher periods; see ClassTeacherManager for the rules.</summary>
    public interface IClassTeacherManager
    {
        Task<List<ClassTeacherAssignmentInfo>> GetCurrentAsync();
        Task<List<ClassTeacherAssignmentInfo>> GetCurrentForEmployeeAsync(int employeeId);
        Task<List<ClassTeacherAssignmentInfo>> GetHistoryAsync(int? classId, int? sectionId, int? employeeId);

        /// <summary>Assigns, replaces, or changes the attendance permission of the class / section teacher.</summary>
        /// <param name="today">Institute date the change takes effect.</param>
        Task<ClassTeacherResult> AssignAsync(ClassTeacherAssignRequest request, DateTime today, string userId);

        /// <summary>Ends the current period of the class / section without a successor.</summary>
        Task<ClassTeacherResult> RemoveAsync(int classId, int? sectionId, string note, DateTime today, string userId);
    }
}
