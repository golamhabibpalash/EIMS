using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS.Entities.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class AttendanceMachineRepository : Repository<Tran_MachineRawPunch>, IAttendanceMachineRepository
    {
        public AttendanceMachineRepository(ApplicationDbContext context) : base(context)
        {

        }

        public async Task<List<Tran_MachineRawPunch>> GetAllAttendanceByDateAsync(DateTime dateTime)
        {
            List<Tran_MachineRawPunch> allAttendance = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Date == dateTime.Date)
                .ToListAsync();
            return allAttendance;
        }

        public async Task<IEnumerable<AttendanceVM>> GetAttendanceByDateAsync(string attendanceFor, string date, string attendanceType, int? aSessionId, int? aClassId)
        {
            // The date arrives from an <input type="date"> as yyyy-MM-dd; a
            // culture-default parse mis-reads that on Linux.
            if (!DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                parsedDate = DateTime.Today;

            var rawPunches = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Date == parsedDate.Date)
                .ToListAsync();

            // One entry per enrolled PIN, holding that PIN's first punch of the day. Keyed by the
            // normalized PIN (see AttendancePinMatcher) so "0123" and "123" resolve to the same
            // entry - a raw string key here was why a student enrolled with a leading zero showed
            // up unpunched on this screen even though the monthly report matched them correctly.
            var firstPunchByPin = rawPunches
                .Select(p => new { Pin = AttendancePinMatcher.Normalize(p.CardNo), p.PunchDatetime })
                .Where(p => p.Pin != null)
                .GroupBy(p => p.Pin)
                .ToDictionary(g => g.Key, g => g.Min(p => p.PunchDatetime));

            // Candidates are tried in order, so the current enrolment scheme
            // (UniqueId / MachineUserId) wins and the legacy one (roll / id) only
            // answers for punches captured before it.
            string PunchTimeFor(params string[] candidatePins)
            {
                foreach (var pin in candidatePins)
                {
                    var normalized = AttendancePinMatcher.Normalize(pin);
                    if (normalized != null && firstPunchByPin.TryGetValue(normalized, out var first))
                        return first.ToString("hh:mm:ss tt");
                }
                return null;
            }

            var result = new List<AttendanceVM>();

            if (IsEmployeeAttendance(attendanceFor))
            {
                var employees = await _context.Employee
                    .Include(e => e.Designation)
                    .Where(e => e.Status)
                    .ToListAsync();

                result = employees.Select(e => new AttendanceVM
                {
                    CardNo = string.IsNullOrWhiteSpace(e.MachineUserId) ? e.Id.ToString() : e.MachineUserId,
                    Name = e.EmployeeName,
                    Class_Designation = e.Designation?.DesignationName,
                    Phone = e.Phone,
                    GuardianPhone = "",
                    PunchTime = PunchTimeFor(e.MachineUserId, e.Id.ToString()),
                    SectionId = null
                }).ToList();
            }
            else
            {
                var studentsQuery = _context.Student
                    .Include(s => s.AcademicClass)
                    .Include(s => s.AcademicSection)
                    .Where(s => s.Status)
                    .AsQueryable();

                if (aSessionId.HasValue)
                    studentsQuery = studentsQuery.Where(s => s.AcademicSessionId == aSessionId.Value);

                if (aClassId.HasValue)
                    studentsQuery = studentsQuery.Where(s => s.AcademicClassId == aClassId.Value);

                var students = await studentsQuery.ToListAsync();

                result = students.Select(s => new AttendanceVM
                {
                    CardNo = s.ClassRoll.ToString(),
                    Name = s.Name,
                    Class_Designation = s.AcademicClass?.Name,
                    Phone = s.PhoneNo,
                    GuardianPhone = s.GuardianPhone,
                    PunchTime = PunchTimeFor(AttendancePinMatcher.StudentPins(s.MachineUserId, s.UniqueId, s.ClassRoll)),
                    SectionId = s.AcademicSectionId
                }).ToList();
            }

            // "attended"/"absent" come from the search screen; anything else
            // (including the "all" default) means no filter.
            if (string.Equals(attendanceType, "attended", StringComparison.OrdinalIgnoreCase))
                result = result.Where(r => !string.IsNullOrEmpty(r.PunchTime)).ToList();
            else if (string.Equals(attendanceType, "absent", StringComparison.OrdinalIgnoreCase))
                result = result.Where(r => string.IsNullOrEmpty(r.PunchTime)).ToList();

            return result;
        }

        // The search form sends "employees"/"students"; accept every spelling
        // that has been in use rather than silently returning nothing when one drifts.
        private static bool IsEmployeeAttendance(string attendanceFor) =>
            !string.IsNullOrWhiteSpace(attendanceFor) &&
            (attendanceFor.Trim().Equals("e", StringComparison.OrdinalIgnoreCase) ||
             attendanceFor.Trim().StartsWith("employee", StringComparison.OrdinalIgnoreCase));

        public async Task<List<Tran_MachineRawPunch>> GetAttendanceByDateRangeAsync(string StartDate, string EndDate)
        {
            DateTime start = DateTime.Parse(StartDate);
            DateTime end = DateTime.Parse(EndDate);

            var attendanceList = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Date >= start.Date && t.PunchDatetime.Date <= end.Date)
                .ToListAsync();
            return attendanceList;
        }

        public async Task<List<Tran_MachineRawPunch>> GetAttendanceByMonthSingleStudent(int studentId, string monthYear)
        {
            // Callers pass month-then-4-digit-year ("012026", or the unpadded "12026"): the last four
            // characters are the year, whatever precedes them is the month. (The old code read it as
            // YYYYMM, which matched no caller and always returned nothing - every percentage was 0.)
            if (string.IsNullOrWhiteSpace(monthYear))
            {
                return new List<Tran_MachineRawPunch>();
            }
            monthYear = monthYear.Trim();
            if (monthYear.Length < 5
                || !int.TryParse(monthYear[^4..], out int year)
                || !int.TryParse(monthYear[..^4], out int month)
                || month < 1 || month > 12)
            {
                return new List<Tran_MachineRawPunch>();
            }

            // Punches store the machine PIN in CardNo, not the student's database id. Match the same
            // way every other attendance screen does: against the student's enrolled PIN / UniqueId /
            // class roll (with leading-zero variants), via AttendancePinMatcher.
            var student = await _context.Student.AsNoTracking().FirstOrDefaultAsync(s => s.Id == studentId);
            if (student == null)
            {
                return new List<Tran_MachineRawPunch>();
            }
            var pins = AttendancePinMatcher.StudentPins(student.MachineUserId, student.UniqueId, student.ClassRoll)
                .SelectMany(AttendancePinMatcher.KeyVariants)
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct()
                .ToList();
            if (pins.Count == 0)
            {
                return new List<Tran_MachineRawPunch>();
            }

            return await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Year == year && t.PunchDatetime.Month == month && pins.Contains(t.CardNo))
                .ToListAsync();
        }

        public async Task<List<Tran_MachineRawPunch>> GetCheckinDataByDateAsync(string date)
        {
            DateTime parsedDate = DateTime.ParseExact(date, "dd-MM-yyyy", CultureInfo.InvariantCulture);
            try
            {
                var result = await _context.Tran_MachineRawPunch
                    .Where(t => t.PunchDatetime.Date == parsedDate.Date)
                    .ToListAsync();
                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Tran_MachineRawPunch>> GetEmpCheckinDataByDateAsync(string date)
        {
            DateTime parsedDate = DateTime.ParseExact(date, "dd-MM-yyyy", CultureInfo.InvariantCulture);
            try
            {
                var result = await _context.Tran_MachineRawPunch
                    .Where(t => t.PunchDatetime.Date == parsedDate.Date)
                    .ToListAsync();
                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Tran_MachineRawPunch>> GetCheckOutDataByDateAsync(string date)
        {
            DateTime parsedDate = DateTime.ParseExact(date, "dd-MM-yyyy", CultureInfo.InvariantCulture);
            try
            {
                var result = await _context.Tran_MachineRawPunch
                    .Where(t => t.PunchDatetime.Date == parsedDate.Date)
                    .ToListAsync();
                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Employee>> GetTodaysAbsentEmployeeAsync(string date)
        {
            var punchedPins = await GetPunchedPinsAsync(date);
            try
            {
                var activeEmployees = await _context.Employee
                    .Where(e => e.Status)
                    .ToListAsync();

                // A punch resolves through the enrolled PIN (MachineUserId);
                // legacy punches captured under the employee id still count.
                var absentEmployees = activeEmployees
                    .Where(e => !HasPunch(punchedPins, e.MachineUserId, e.Id.ToString()))
                    .ToList();

                return absentEmployees;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<Student>> GetTodaysAbsentStudentAsync(string date)
        {
            var punchedPins = await GetPunchedPinsAsync(date);
            try
            {
                var activeStudents = await _context.Student
                    .Where(s => s.Status)
                    .ToListAsync();

                // A punch resolves through the enrolled PIN (MachineUserId, else UniqueId);
                // legacy punches captured under the class roll still count.
                var absentStudents = activeStudents
                    .Where(s => !HasPunch(punchedPins, AttendancePinMatcher.StudentPins(s.MachineUserId, s.UniqueId, s.ClassRoll)))
                    .ToList();

                return absentStudents;
            }
            catch (Exception)
            {
                throw;
            }
        }

        // Distinct, normalized CardNo values punched on the given day (see AttendancePinMatcher -
        // "0123" and "123" collapse to the same entry). The machine stores whatever PIN was
        // enrolled, so callers match it against the person's UniqueId / MachineUserId (with a
        // roll / id fallback).
        private async Task<HashSet<string>> GetPunchedPinsAsync(string date)
        {
            // Callers pass the date as "dd-MM-yyyy"; TryParseExact keeps this culture-independent
            // (server culture is typically en-US, where plain TryParse reads it as MM-dd-yyyy and fails).
            if (!DateTime.TryParseExact(date, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                parsedDate = DateTime.Today;

            var cardNos = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Date == parsedDate.Date)
                .Select(t => t.CardNo)
                .ToListAsync();

            return cardNos
                .Select(AttendancePinMatcher.Normalize)
                .Where(c => c != null)
                .ToHashSet();
        }

        public async Task<HashSet<string>> GetPunchedPinsOnAsync(DateTime day)
        {
            // A half-open range on the raw column (not PunchDatetime.Date) so both providers can
            // seek IX_Tran_MachineRawPunch_PunchDatetime instead of reading the whole table.
            var start = day.Date;
            var end = start.AddDays(1);
            var cardNos = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime >= start && t.PunchDatetime < end)
                .Select(t => t.CardNo)
                .ToListAsync();

            return cardNos
                .Select(AttendancePinMatcher.Normalize)
                .Where(c => c != null)
                .ToHashSet();
        }

        private static bool HasPunch(HashSet<string> punchedPins, params string[] candidatePins)
        {
            foreach (var pin in candidatePins)
            {
                var normalized = AttendancePinMatcher.Normalize(pin);
                if (normalized != null && punchedPins.Contains(normalized))
                    return true;
            }
            return false;
        }

        public async Task<Tran_MachineRawPunch> GetTodaysAttendanceByUserIdAsync(int attendanceId)
        {
            // CardNo is matched against attendanceId (an int, so it never carries a leading zero
            // itself) with the same tolerant comparison used everywhere else - a query predicate
            // can't call AttendancePinMatcher, so today's punches are fetched once and matched in
            // memory (this also drops the previous, separate, unused fetch of the same rows).
            var todaysPunches = await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime.Date == DateTime.Now.Date)
                .ToListAsync();

            return todaysPunches.FirstOrDefault(m => AttendancePinMatcher.Matches(m.CardNo, attendanceId.ToString()));
        }

        // ---- Class / section attendance screen ----

        public async Task<List<ClassAttendanceStudent>> GetClassAttendanceStudentsAsync(int classId, int? sectionId)
        {
            var query = _context.Student.Where(s => s.Status && s.AcademicClassId == classId);
            if (sectionId.HasValue)
                query = query.Where(s => s.AcademicSectionId == sectionId.Value);

            return await query
                .OrderBy(s => s.AcademicSection.Name)
                .ThenBy(s => s.ClassRoll)
                .Select(s => new ClassAttendanceStudent
                {
                    StudentId = s.Id,
                    Name = s.Name,
                    NameBangla = s.NameBangla,
                    ClassRoll = s.ClassRoll,
                    UniqueId = s.UniqueId,
                    MachineUserId = s.MachineUserId,
                    Photo = s.Photo,
                    ClassName = s.AcademicClass.Name,
                    SectionId = s.AcademicSectionId,
                    SectionName = s.AcademicSection.Name
                })
                .ToListAsync();
        }

        public async Task<List<AttendancePunchInfo>> GetPunchInfoForDayAsync(DateTime day)
        {
            // A plain range keeps the PunchDatetime index usable (".Date ==" does not).
            var start = day.Date;
            var end = start.AddDays(1);
            return await _context.Tran_MachineRawPunch
                .Where(t => t.PunchDatetime >= start && t.PunchDatetime < end)
                .Select(t => new AttendancePunchInfo
                {
                    Id = t.Tran_MachineRawPunchId,
                    CardNo = t.CardNo,
                    PunchDatetime = t.PunchDatetime,
                    IsManual = t.ISManual == 'Y' || t.ISManual == 'y'
                })
                .ToListAsync();
        }

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            // EnableRetryOnFailure is on, so a bare BeginTransaction throws; run inside the
            // execution strategy, which also retries a serialization conflict between two savers.
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(isolationLevel);
                var result = await work();
                if (commit(result))
                {
                    await transaction.CommitAsync();
                }
                else
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                }
                return result;
            });
        }

        public async Task ApplyPunchChangesAsync(IReadOnlyCollection<Tran_MachineRawPunch> adds, IReadOnlyDictionary<int, DateTime> retimes, IReadOnlyCollection<int> removeIds)
        {
            var touchedIds = retimes.Keys.Concat(removeIds).Distinct().ToList();
            if (touchedIds.Count > 0)
            {
                var existing = await _context.Tran_MachineRawPunch
                    .AsTracking()
                    .Where(t => touchedIds.Contains(t.Tran_MachineRawPunchId))
                    .ToListAsync();
                foreach (var punch in existing)
                {
                    if (removeIds.Contains(punch.Tran_MachineRawPunchId))
                    {
                        _context.Tran_MachineRawPunch.Remove(punch);
                    }
                    else if (retimes.TryGetValue(punch.Tran_MachineRawPunchId, out var at))
                    {
                        punch.PunchDatetime = at;
                        punch.P_Day = at.DayOfWeek.ToString()[0];
                    }
                }
            }
            if (adds.Count > 0)
            {
                _context.Tran_MachineRawPunch.AddRange(adds);
            }
            await _context.SaveChangesAsync();
        }

    }
}
