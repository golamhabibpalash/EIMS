using SMS.BLL.Contracts.Base;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    public interface IOffDayManager:IManager<OffDay>
    {
        Task<List<DateTime>> GetMonthlyHolidaysAsync(string monthYear);
        Task<List<OffDay>> GetYearlyHolidaysAsync(int Year);

        /// <summary>Holidays that touch <paramref name="year"/> (start, end or span it).</summary>
        Task<List<OffDay>> GetHolidaysTouchingYearAsync(int year);

        /// <summary>
        /// Saves the year planner's chosen days: days already holidays are skipped, the rest become
        /// OffDay records (consecutive days with the same name and type share one), in one save.
        /// </summary>
        /// <param name="validTypeIds">Holiday types that exist; any other type id is refused.</param>
        Task<SMS.Entities.AdditionalModels.HolidayPlanResult> SaveYearPlanAsync(
            SMS.Entities.AdditionalModels.HolidayPlanRequest request, ISet<int> validTypeIds, string userId);
    }
}
