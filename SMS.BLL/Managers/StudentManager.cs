using BLL.Managers.Base;
using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS.Entities.AdditionalModels.StudentVM;
using SMS.Entities.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers
{
    public class StudentManager : Manager<Student>, IStudentManager
    {
        private readonly IStudentRepository _studentRepository;
        private readonly IAttendanceMachineManager _attendanceMachineManager;
        private readonly IAcademicSessionManager _academicSessionManager;
        private readonly IOffDayManager _offDayManager;
        private readonly IInstituteManager _instituteManager;

        public StudentManager(IStudentRepository studentRepository, IAttendanceMachineManager attendanceMachineManager, IAcademicSessionManager academicSessionManager, IOffDayManager offDayManager, IInstituteManager instituteManager) : base(studentRepository)
        {
            _studentRepository = studentRepository;
            _attendanceMachineManager = attendanceMachineManager;
            _academicSessionManager = academicSessionManager;
            _offDayManager = offDayManager;
            _instituteManager = instituteManager;
        }

        public async Task<List<StudentListVM>> GetCurrentStudentListAsync(int? AcademicClassId, int? AcademicSectionId)
        {
            return await _studentRepository.GetCurrentStudentListAsync(AcademicClassId, AcademicSectionId);
        }

        public async Task<List<Student>> GetActiveSessionStudentsSummaryAsync(int sessionId)
        {
            return await _studentRepository.GetActiveSessionStudentsSummaryAsync(sessionId);
        }

        public async Task<Student> GetStudentByClassRollAsync(int classRoll)
        {
            return await _studentRepository.GetStudentByClassRollAsync(classRoll);
        }
        public async Task<Student> GetStudentByAttendancePinAsync(string pin)
        {
            return await _studentRepository.GetStudentByAttendancePinAsync(pin);
        }
        public async Task<Student> GetStudentByUniqueIdAsync(string uniqueId)
        {
            return await _studentRepository.GetStudentByUniqueIdAsync(uniqueId);
        }

        public async Task<Student> GetStudentByClassRollAsync(int id, int classRoll)
        {
            return await _studentRepository.GetStudentByClassRollAsync(id, classRoll);
        }

        public async Task<List<Student>> GetStudentsByClassIdAndSessionIdAsync(int sessionId, int classId)
        {
            return await _studentRepository.GetStudentsByClassIdAndSessionIdAsync(sessionId, classId);
        }

        public async Task<List<Student>> GetStudentsByClassSessionSectionAsync(int sessionId, int classId, int sectionId)
        {
            return await _studentRepository.GetStudentsByClassSessionSectionAsync(sessionId, classId, sectionId);
        }

        public async Task<List<Student>> GetStudentsForExportAsync(int sessionId, int classId, int sectionId)
        {
            return await _studentRepository.GetStudentsForExportAsync(sessionId, classId, sectionId);
        }
        public async Task<string> GetUniqueIdByStudentId(int stuId)
        {
            Student student = await _studentRepository.GetByIdAsync(stuId);
            return student.UniqueId;
        }

        public async Task<List<StudentListVM>> GetStudentsBySearch(string search)
        {
            search = search.Trim().ToLower();
            var students = await _studentRepository.GetAllAsync();

            students = students
                .Where(s =>
                    (s.Name?.ToLower().Contains(search) ?? false) ||
                    (s.NameBangla?.Contains(search) ?? false) ||
                    (s.UniqueId?.Contains(search) ?? false) ||
                    (s.AcademicClass?.Name?.ToLower().Contains(search) ?? false) ||
                    (s.ClassRoll.ToString().Contains(search)) ||
                    (s.AcademicSection?.Name?.ToLower().Contains(search) ?? false) ||
                    (s.PhoneNo?.Contains(search) ?? false) ||
                    (s.GuardianPhone?.Contains(search) ?? false))
                .ToList();


            List<StudentListVM> studentListVMs = new();

            studentListVMs = students.Select(student => new StudentListVM
            {
                Id = student.Id,
                ClassRoll = student.ClassRoll,
                Photo = student.Photo,
                StudentName = student.Name,
                NameBangla = student.NameBangla,
                ClassName = student.AcademicClass?.Name,
                SectionName = student.AcademicSection?.Name,
                PhoneNo = student.PhoneNo,
                SessionName = student.AcademicSession?.Name,
                Gender = student.Gender?.Name,
                Status = student.Status,
                ClassSerial = student.AcademicClass?.ClassSerial,
                IsResidential = student.IsResidential,
                UniqueId = student.UniqueId,
                GuardianPhone = student.GuardianPhone
            }).ToList();
            return studentListVMs;
        }

        public async Task<ProfileAttendance> GetProfileAttendanceAsync(int id)
        {
            Student student = await _studentRepository.GetByIdAsync(id);

            ProfileAttendance profileAttendance = new ProfileAttendance();

            var todaysAttendance = await _attendanceMachineManager.GetTodaysAttendanceByUserIdAsync(Convert.ToInt32(student.UniqueId));
            if (todaysAttendance == null)
            {
                profileAttendance.TodaysAttendance = "You are absent today";
            }
            else
            {
                var instituteInfo = await _instituteManager.GetFirstOrDefaultAsync();

                DateTime schoolLateTime = Convert.ToDateTime(instituteInfo.LateTime);
                if (todaysAttendance.PunchDatetime.Hour > schoolLateTime.Hour)
                {
                    profileAttendance.TodaysAttendance = "You are late today ( " + todaysAttendance.PunchDatetime.ToString("hh:mm tt") + ")";
                }
                else
                {
                    profileAttendance.TodaysAttendance = "You are attended (" + todaysAttendance.PunchDatetime.ToString("hh:mm tt") + ") today";
                }
            }

            var currentSession = await _academicSessionManager.GetCurrentAcademicSessionAsync();
            profileAttendance.CurrentSession = currentSession;
            Dictionary<int, int> monthWiseAttendance = new Dictionary<int, int>();
            var institute = await _instituteManager.GetByIdAsync(1);
            
            var currentSessonsAllAttendances = await _attendanceMachineManager.GetSessionWiseAttendanceByStudentUniqueIdAsync(currentSession.Id, student.UniqueId, student.MachineUserId, student.ClassRoll);
            if (currentSessonsAllAttendances!=null && currentSessonsAllAttendances?.Count>0)
            {
                currentSessonsAllAttendances = currentSessonsAllAttendances.DistinctBy(s => s.PunchDatetime.Date).ToList();

                
                foreach (var attendance in currentSessonsAllAttendances)
                {
                    //Late Arrivals
                    if (attendance.PunchDatetime.TimeOfDay > institute.StartingTime.TimeOfDay)
                    {
                        profileAttendance.LateArrivals += 1;
                    }
                    int currentMonth = attendance.PunchDatetime.Month;
                    if (monthWiseAttendance.TryGetValue(currentMonth, out int value))
                    {
                        monthWiseAttendance[currentMonth] = ++value;
                    }
                    else
                    {
                        monthWiseAttendance[currentMonth] = 1;
                    }
                }
            }
            

            //Overall Attendance - counted against the days school was actually held this
            // session (distinct dates with any institute punch, up to today), not raw calendar
            // days. Holidays and closed days carry no punches so they drop out naturally, and
            // early in the session the figures stay sensible (no huge absent count before many
            // days have been held). The session year is resolved from the name (handles range
            // names like "2026-2027") and matches the year the punch queries use - see
            // SessionYear / AttendanceMachineManager.
            int sessionYear = SessionYear.Resolve(currentSession.Name, DateTime.Today.Year);
            var instituteHeldDates = await _attendanceMachineManager.GetInstituteAttendanceDatesAsync(currentSession.Id);
            int totalHeldDays = instituteHeldDates.Count;
            int totalPresent = monthWiseAttendance.Values.Sum();   // distinct days present (built above)

            profileAttendance.DaysPresent = totalPresent;
            profileAttendance.DaysAbsent = Math.Max(0, totalHeldDays - totalPresent);
            profileAttendance.OverallAttendance = totalHeldDays > 0
                ? Math.Round((totalPresent * 100.0) / totalHeldDays, 1)
                : 0;

            //monthWiseAttendance - one row per month school was held (so a month the student
            // missed entirely still shows), oldest first; the client flags the current month so
            // it can be shown first and expanded.
            var heldDaysByMonth = instituteHeldDates
                .GroupBy(d => d.Month)
                .ToDictionary(g => g.Key, g => g.Count());
            bool currentSessionIsThisYear = sessionYear == DateTime.Today.Year;

            foreach (var month in heldDaysByMonth.Keys.OrderBy(m => m))
            {
                int heldDays = heldDaysByMonth[month];
                int present = monthWiseAttendance.TryGetValue(month, out int p) ? p : 0;
                int delay = currentSessonsAllAttendances?
                    .Where(s => s.PunchDatetime.Month == month)
                    .Count(s => s.PunchDatetime.TimeOfDay > institute.StartingTime.TimeOfDay) ?? 0;
                int percentage = heldDays > 0 ? (int)Math.Round((present * 100.0) / heldDays) : 0;

                profileAttendance.MonthlyAttendances.Add(new MonthlyAttendance
                {
                    MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month),
                    MonthNumber = month,
                    IsCurrent = currentSessionIsThisYear && month == DateTime.Today.Month,
                    TotalDays = heldDays,
                    DaysPresent = present,
                    DaysAbsent = Math.Max(0, heldDays - present),
                    LateArrivals = delay,
                    Percentage = percentage,
                    Status = GetAttendanceStatus(percentage).Status,
                    StatusColor = GetAttendanceStatus(percentage).Color
                });
            }

            return profileAttendance;
        }

        public async Task<ProfileDocument> GetStudentProfileDocuments(int id)
        {
            var student = await _studentRepository.GetByIdAsync(id);
            if (student== null)
            {
                return new ProfileDocument();
            }
            var profileDocument = new ProfileDocument();
            if(student.BirthCertificateImage!=null)
            {
                DocInfo birthCertificate = new DocInfo()
                {
                    DocumentName = "Birth Certificate",
                    DocUrl = student.BirthCertificateImage,
                    DocType = ""
                };
                profileDocument.Documents.Add(birthCertificate);
            }
            return profileDocument;
        }

        public async Task<List<Student>> GetStudentsWithSectionBySectionIdAsync(int academicSectionId, int? classId = null, int? sessionId = null, bool? isResidential = null)
        {
            return await _studentRepository.GetStudentsWithSectionBySectionIdAsync(academicSectionId, classId, sessionId, isResidential);
        }

        public async Task<List<Student>> GetStudentsWithSectionByClassSessionResidentialAsync(int classId, int sessionId, bool isResidential)
        {
            return await _studentRepository.GetStudentsWithSectionByClassSessionResidentialAsync(classId, sessionId, isResidential);
        }

        private (string Status, string Color) GetAttendanceStatus(int percentage)
        {
            if (percentage >= 80) return ("Excellent", "Green");
            if (percentage >= 50) return ("Good", "Blue");
            if (percentage >= 26) return ("Average", "Orange");
            if (percentage >= 1) return ("Poor", "Red");
            return ("No Data", "Gray");
        }

        public Task<List<Student>> GetAccountLookupAsync(ICollection<int> ids, ICollection<string> uniqueIds) =>
            _studentRepository.GetAccountLookupAsync(ids, uniqueIds);

        public Task<List<Student>> GetBanglaNamesAsync(ICollection<int> ids) =>
            _studentRepository.GetBanglaNamesAsync(ids);

        public Task<List<Student>> SearchForAccountsAsync(string term, int max) =>
            _studentRepository.SearchForAccountsAsync(term, max);
    }
}
