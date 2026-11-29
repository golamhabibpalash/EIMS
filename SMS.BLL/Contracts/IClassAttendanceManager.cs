using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>Whole-class (or section) attendance for the current day; see ClassAttendanceManager.</summary>
    public interface IClassAttendanceManager
    {
        /// <param name="now">Current time in the institute's time zone; its date is "today".</param>
        Task<List<ClassAttendanceRow>> GetClassAttendanceAsync(int classId, int? sectionId, DateTime now);

        /// <param name="now">Current time in the institute's time zone; only that date can be written.</param>
        Task<ManualAttendanceResult> SaveAsync(ManualAttendanceRequest request, DateTime now);
    }
}
