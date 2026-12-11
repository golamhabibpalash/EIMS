using SMS.DAL.Contracts.Base;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    public interface IAttendanceMachineRepository : IRepository<Tran_MachineRawPunch>
    {
        Task<List<Tran_MachineRawPunch>> GetAllAttendanceByDateAsync(DateTime dateTime);
        Task<IEnumerable<AttendanceVM>> GetAttendanceByDateAsync(string attendanceFor, string date, string attendanceType, int? aSessionId, int? aClassId);

        Task<Tran_MachineRawPunch> GetTodaysAttendanceByUserIdAsync(int attendanceId);
        Task<List<Tran_MachineRawPunch>> GetCheckinDataByDateAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetEmpCheckinDataByDateAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetCheckOutDataByDateAsync(string date);
        Task<List<Student>> GetTodaysAbsentStudentAsync(string date);
        /// <summary>Normalized PINs (CardNo) punched on the given day; see AttendancePinMatcher.</summary>
        Task<HashSet<string>> GetPunchedPinsOnAsync(DateTime day);
        Task<List<Tran_MachineRawPunch>> GetAttendanceByDateRangeAsync(string StartDate, string EndDate);
        Task<List<Employee>> GetTodaysAbsentEmployeeAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetAttendanceByMonthSingleStudent(int studentId, string monthYear);

        // ---- Class / section attendance screen ----

        /// <summary>Active students of a class, optionally one section, ordered by roll.</summary>
        Task<List<ClassAttendanceStudent>> GetClassAttendanceStudentsAsync(int classId, int? sectionId);

        /// <summary>Every punch (students and staff) recorded on <paramref name="day"/>, lightweight.</summary>
        Task<List<AttendancePunchInfo>> GetPunchInfoForDayAsync(DateTime day);

        /// <summary>Runs <paramref name="work"/> in one transaction (retry-safe); commits only when <paramref name="commit"/> says so.</summary>
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);

        /// <summary>
        /// Inserts, re-times and deletes punches in one SaveChanges. Errors are thrown, not
        /// swallowed, so the surrounding transaction rolls back.
        /// </summary>
        Task ApplyPunchChangesAsync(IReadOnlyCollection<Tran_MachineRawPunch> adds, IReadOnlyDictionary<int, DateTime> retimes, IReadOnlyCollection<int> removeIds);

    }
}
