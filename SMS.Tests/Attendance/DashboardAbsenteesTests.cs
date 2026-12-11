using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Managers;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using Xunit;

namespace SMS.Tests.Attendance
{
    /// <summary>
    /// The dashboard's present / absent figures: who among the already-loaded students and
    /// employees has no punch on the day, and the day boundaries of the punch lookup.
    /// </summary>
    public class DashboardAbsenteesTests
    {
        private const int SessionId = 1;
        private static readonly DateTime Day = new(2026, 12, 7);

        private readonly ApplicationDbContext _db;
        private readonly AttendanceMachineManager _manager;
        private readonly StudentRepository _students;

        public DashboardAbsenteesTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);

            _db.AcademicClass.Add(new AcademicClass { Id = 6, Name = "Six", Status = true });
            _db.AcademicSection.Add(new AcademicSection { Id = 1, Name = "A", AcademicClassId = 6, Status = true });
            _db.Student.AddRange(
                Student(1, "By unique id", roll: 1, uniqueId: "1001"),
                Student(2, "By machine pin", roll: 2, uniqueId: "1002", machinePin: "777"),
                Student(3, "Leading zero", roll: 3, uniqueId: "01003"),
                Student(4, "Absent", roll: 4, uniqueId: "1004"),
                Student(5, "Punched yesterday only", roll: 5, uniqueId: "1005"),
                Student(6, "Punched tomorrow only", roll: 6, uniqueId: "1006"),
                Student(7, "Left school", roll: 7, uniqueId: "1007", active: false),
                Student(8, "Other session", roll: 8, uniqueId: "1008", sessionId: 2));
            _db.Employee.AddRange(
                new Employee { Id = 50, EmployeeName = "Teacher present", EmployeeNameBangla = "Teacher present", MachineUserId = "9001", Status = true },
                new Employee { Id = 51, EmployeeName = "Teacher legacy id", EmployeeNameBangla = "Teacher legacy id", Status = true },
                new Employee { Id = 52, EmployeeName = "Teacher absent", EmployeeNameBangla = "Teacher absent", MachineUserId = "9003", Status = true });
            _db.Tran_MachineRawPunch.AddRange(
                Punch("1001", Day.AddHours(7.5)),
                Punch("777", Day.AddHours(8)),
                Punch("1003", Day.AddHours(8)),             // student's UniqueId is "01003"
                Punch("1005", Day.AddMinutes(-1)),          // 23:59 the day before
                Punch("1006", Day.AddDays(1)),              // 00:00 the day after
                Punch("9001", Day.AddHours(9)),
                Punch("51", Day.AddHours(9)));
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            var punches = new AttendanceMachineRepository(_db);
            _manager = new AttendanceMachineManager(punches, new AcademicSessionRepository(_db));
            _students = new StudentRepository(_db);
        }

        [Fact]
        public async Task Summary_lists_only_the_sessions_active_students_with_class_and_section_names()
        {
            var students = await _students.GetActiveSessionStudentsSummaryAsync(SessionId);

            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, students.Select(s => s.Id).OrderBy(id => id));
            Assert.All(students, s =>
            {
                Assert.Equal("Six", s.AcademicClass?.Name);
                Assert.Equal("A", s.AcademicSection?.Name);
            });
        }

        [Fact]
        public async Task Absentees_match_punches_by_pin_unique_id_or_leading_zero_and_only_on_that_day()
        {
            var students = await _students.GetActiveSessionStudentsSummaryAsync(SessionId);
            var employees = await _db.Employee.Where(e => e.Status).ToListAsync();

            var (absentStudents, absentEmployees) = await _manager.GetAbsenteesAsync(Day, students, employees);

            Assert.Equal(new[] { 4, 5, 6 }, absentStudents.Select(s => s.Id).OrderBy(id => id));
            Assert.Equal(1, absentEmployees);
        }

        private static Student Student(int id, string name, int roll, string uniqueId,
            string machinePin = null, bool active = true, int sessionId = SessionId) => new()
            {
                Id = id,
                Name = name,
                ClassRoll = roll,
                UniqueId = uniqueId,
                MachineUserId = machinePin,
                AcademicClassId = 6,
                AcademicSectionId = 1,
                AcademicSessionId = sessionId,
                Status = active,
            };

        private static Tran_MachineRawPunch Punch(string cardNo, DateTime at) => new()
        {
            CardNo = cardNo,
            PunchDatetime = at,
            ISManual = 'N',
            P_Day = 'N',
        };
    }
}
