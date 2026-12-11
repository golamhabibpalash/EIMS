using SMS.BLL.Contracts.Base;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    public interface IAttendanceMachineManager : IManager<Tran_MachineRawPunch>
    {
        Task<List<Tran_MachineRawPunch>> GetAllAttendanceByDateAsync(DateTime dateTime);
        Task<IEnumerable<AttendanceVM>> GetAttendanceByDateAsync(string attendanceFor, string date, string attendanceType, int? aSessionId, int? aClassId, int? aSectionId);

        Task<Tran_MachineRawPunch> GetTodaysAttendanceByUserIdAsync(int attendanceId);
        Task<List<Tran_MachineRawPunch>> GetCheckinDataByDateAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetEmpCheckinDataByDateAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetCheckOutDataByDateAsync(string date);
        Task<List<Student>> GetTodaysAbsentStudentAsync(string date);
        /// <summary>
        /// Who among <paramref name="students"/> / <paramref name="employees"/> has no punch on
        /// <paramref name="day"/>, matched the same way as GetTodaysAbsent*Async but without
        /// reloading the people. One punch query for both.
        /// </summary>
        Task<(List<Student> AbsentStudents, int AbsentEmployees)> GetAbsenteesAsync(
            DateTime day, IEnumerable<Student> students, IEnumerable<Employee> employees);
        Task<List<Tran_MachineRawPunch>> GetAttendanceByDateRangeAsync(string StartDate, string EndDate);
        Task<List<Employee>> GetTodaysAbsentEmployeeAsync(string date);
        Task<List<Tran_MachineRawPunch>> GetAttendanceByMonthSingleStudent(int studentId, string monthYear);
        /// <summary>A student's punches in the session year, matched by MachineUserId / UniqueId / roll (leading-zero tolerant).</summary>
        Task<List<Tran_MachineRawPunch>> GetSessionWiseAttendanceByStudentUniqueIdAsync(int sessionId, string uniqueId, string machineUserId = null, int classRoll = 0);
        /// <summary>Distinct calendar dates (up to today) on which the institute recorded any attendance this session - i.e. the days school was actually held.</summary>
        Task<List<DateTime>> GetInstituteAttendanceDatesAsync(int sessionId);
    }
}
