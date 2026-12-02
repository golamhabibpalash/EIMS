using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.ClassAttendance;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS_App.Controllers;
using Xunit;

namespace SMS.Tests.Attendance
{
    /// <summary>Class / section attendance: today only, machine punches read-only, one manual punch per student.</summary>
    public class ClassAttendanceTests
    {
        // 10:30 on a school day, institute time.
        private static readonly DateTime Now = new(2026, 11, 29, 10, 30, 0);
        private static string Today => Now.ToString("yyyy-MM-dd");

        private const int ClassSix = 6, ClassSeven = 7, SectionA = 61, SectionB = 62;

        private readonly ApplicationDbContext _db;
        private readonly ClassAttendanceManager _manager;

        public ClassAttendanceTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

            _db.AcademicClass.AddRange(
                new AcademicClass { Id = ClassSix, Name = "Six", Status = true },
                new AcademicClass { Id = ClassSeven, Name = "Seven", Status = true });
            _db.AcademicSection.AddRange(
                new AcademicSection { Id = SectionA, Name = "A", AcademicClassId = ClassSix, Status = true },
                new AcademicSection { Id = SectionB, Name = "B", AcademicClassId = ClassSix, Status = true });
            _db.Student.AddRange(
                Student(1, "Amina", 1, "1001", SectionA),
                Student(2, "Babul", 2, "1002", SectionA),
                Student(3, "Chaya", 3, "1003", SectionB),
                Student(4, "Dipu", 4, "1004", SectionB, machinePin: "777"),
                Student(5, "Left school", 5, "1005", SectionA, active: false),
                Student(6, "Other class", 1, "2001", null, classId: ClassSeven));
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            _manager = new ClassAttendanceManager(new AttendanceMachineRepository(_db));
        }

        private static Student Student(int id, string name, int roll, string uniqueId, int? sectionId,
            int classId = ClassSix, bool active = true, string machinePin = null) => new()
            {
                Id = id, Name = name, ClassRoll = roll, UniqueId = uniqueId, MachineUserId = machinePin,
                AcademicClassId = classId, AcademicSectionId = sectionId, Status = active, AcademicSessionId = 1
            };

        private void Punch(string cardNo, DateTime at, char manual = 'N')
        {
            _db.Tran_MachineRawPunch.Add(new Tran_MachineRawPunch
            {
                CardNo = cardNo, PunchDatetime = at, ISManual = manual, P_Day = 'S', MachineNo = manual == 'Y' ? "0" : "1"
            });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();
        }

        private Task<ManualAttendanceResult> Save(params ManualAttendanceChange[] changes) =>
            _manager.SaveAsync(new ManualAttendanceRequest { ClassId = ClassSix, Date = Today, Changes = changes.ToList() }, Now);

        private static ManualAttendanceChange Present(int id, string time = null) => new() { StudentId = id, Present = true, Time = time };
        private static ManualAttendanceChange Absent(int id) => new() { StudentId = id, Present = false };

        private Tran_MachineRawPunch[] PunchesToday() =>
            _db.Tran_MachineRawPunch.AsNoTracking().Where(p => p.PunchDatetime >= Now.Date && p.PunchDatetime < Now.Date.AddDays(1)).ToArray();

        [Fact]
        public async Task A_class_without_a_section_lists_every_active_student_of_all_its_sections()
        {
            var rows = await _manager.GetClassAttendanceAsync(ClassSix, null, Now);

            Assert.Equal(new[] { 1, 2, 3, 4 }, rows.Select(r => r.Student.StudentId).OrderBy(i => i));
            Assert.All(rows, r => Assert.Equal(AttendanceSource.None, r.Source));
        }

        [Fact]
        public async Task A_section_lists_only_its_own_students()
        {
            var rows = await _manager.GetClassAttendanceAsync(ClassSix, SectionB, Now);

            Assert.Equal(new[] { 3, 4 }, rows.Select(r => r.Student.StudentId).OrderBy(i => i));
            Assert.All(rows, r => Assert.Equal("B", r.Student.SectionName));
        }

        [Fact]
        public async Task A_machine_punch_shows_the_student_present_with_the_punch_time()
        {
            Punch("01001", Now.Date.AddHours(7).AddMinutes(52));   // leading zero still matches UniqueId 1001
            Punch("777", Now.Date.AddHours(8));                    // Dipu's machine PIN
            Punch("1002", Now.Date.AddDays(-1).AddHours(8));       // yesterday: ignored

            var rows = (await _manager.GetClassAttendanceAsync(ClassSix, null, Now)).ToDictionary(r => r.Student.StudentId);

            Assert.Equal(AttendanceSource.Machine, rows[1].Source);
            Assert.Equal(new TimeSpan(7, 52, 0), rows[1].PunchTime.Value.TimeOfDay);
            Assert.Equal(AttendanceSource.Machine, rows[4].Source);
            Assert.Equal(AttendanceSource.None, rows[2].Source);
        }

        [Fact]
        public async Task A_machine_punch_cannot_be_changed_or_removed_from_the_class_screen()
        {
            var machineTime = Now.Date.AddHours(7).AddMinutes(45);
            Punch("1001", machineTime);

            var absent = await Save(Absent(1));
            var present = await Save(Present(1, "09:00"));

            Assert.True(absent.Succeeded);
            Assert.Equal(1, absent.SkippedMachine);
            Assert.Equal(1, present.SkippedMachine);
            var only = Assert.Single(PunchesToday());
            Assert.Equal('N', only.ISManual);
            Assert.Equal(machineTime, only.PunchDatetime);
        }

        [Fact]
        public async Task Marking_present_without_a_time_records_a_manual_punch_at_the_current_time()
        {
            var result = await Save(Present(2));

            Assert.Equal(1, result.MarkedPresent);
            var punch = Assert.Single(PunchesToday());
            Assert.Equal("1002", punch.CardNo);
            Assert.Equal('Y', punch.ISManual);
            Assert.Equal(Now.Date.AddHours(10).AddMinutes(30), punch.PunchDatetime);

            var row = (await _manager.GetClassAttendanceAsync(ClassSix, null, Now)).Single(r => r.Student.StudentId == 2);
            Assert.Equal(AttendanceSource.Manual, row.Source);
        }

        [Fact]
        public async Task A_manual_punch_is_stored_under_the_students_machine_PIN_when_there_is_one()
        {
            await Save(Present(4, "08:10"));

            Assert.Equal("777", Assert.Single(PunchesToday()).CardNo);
        }

        [Fact]
        public async Task The_time_can_be_adjusted_and_saving_again_never_duplicates_the_record()
        {
            await Save(Present(2, "08:05"));
            var again = await Save(Present(2, "08:05"));
            var retimed = await Save(Present(2, "08:20"));

            Assert.Equal(1, again.Unchanged);
            Assert.Equal(1, retimed.TimeUpdated);
            var punch = Assert.Single(PunchesToday());
            Assert.Equal(Now.Date.AddHours(8).AddMinutes(20), punch.PunchDatetime);
        }

        [Fact]
        public async Task Extra_manual_duplicates_left_by_older_screens_are_collapsed_to_one()
        {
            Punch("1002", Now.Date.AddHours(8), 'Y');
            Punch("1002", Now.Date.AddHours(8).AddMinutes(1), 'Y');

            await Save(Present(2, "08:00"));

            Assert.Single(PunchesToday());
        }

        [Fact]
        public async Task Marking_absent_removes_only_todays_manual_punch()
        {
            Punch("1002", Now.Date.AddHours(8), 'Y');
            Punch("1002", Now.Date.AddDays(-1).AddHours(8), 'Y');   // yesterday stays
            Punch("1001", Now.Date.AddHours(8));                       // another student's machine punch stays

            var result = await Save(Absent(2));

            Assert.Equal(1, result.MarkedAbsent);
            Assert.Equal("1001", Assert.Single(PunchesToday()).CardNo);
            Assert.Equal(2, _db.Tran_MachineRawPunch.Count());
        }

        [Fact]
        public async Task A_machine_punch_that_arrives_after_the_page_loaded_wins_over_a_manual_save()
        {
            var rows = await _manager.GetClassAttendanceAsync(ClassSix, null, Now);
            Assert.Equal(AttendanceSource.None, rows.Single(r => r.Student.StudentId == 3).Source);
            Punch("1003", Now.Date.AddHours(10));   // the machine sees the student meanwhile

            var result = await Save(Present(3, "09:00"));

            Assert.Equal(1, result.SkippedMachine);
            Assert.Equal('N', Assert.Single(PunchesToday()).ISManual);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public async Task Another_day_is_refused(int dayOffset)
        {
            var result = await _manager.SaveAsync(new ManualAttendanceRequest
            {
                ClassId = ClassSix,
                Date = Now.Date.AddDays(dayOffset).ToString("yyyy-MM-dd"),
                Changes = { Present(1, "08:00") }
            }, Now);

            Assert.False(result.Succeeded);
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task A_missing_or_malformed_date_is_refused()
        {
            var result = await _manager.SaveAsync(new ManualAttendanceRequest { ClassId = ClassSix, Date = "29/11/2026", Changes = { Present(1) } }, Now);

            Assert.False(result.Succeeded);
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task A_time_later_than_now_is_refused()
        {
            var result = await Save(Present(1, "11:00"));

            Assert.False(result.Succeeded);
            Assert.Equal(1, result.ErrorStudentId);
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task A_student_outside_the_selected_class_or_section_is_refused()
        {
            var otherClass = await Save(Present(6));
            var otherSection = await _manager.SaveAsync(new ManualAttendanceRequest
            {
                ClassId = ClassSix, SectionId = SectionA, Date = Today, Changes = { Present(3) }
            }, Now);
            var inactive = await Save(Present(5));

            Assert.False(otherClass.Succeeded);
            Assert.False(otherSection.Succeeded);
            Assert.False(inactive.Succeeded);
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task The_same_student_twice_in_one_submission_is_refused()
        {
            var result = await Save(Present(1, "08:00"), Absent(1));

            Assert.False(result.Succeeded);
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task A_whole_class_is_saved_in_one_go()
        {
            Punch("1001", Now.Date.AddHours(7).AddMinutes(50));

            var result = await Save(Present(1), Present(2, "08:00"), Present(3, "08:10"), Absent(4));

            Assert.True(result.Succeeded);
            Assert.Equal(1, result.SkippedMachine);
            Assert.Equal(2, result.MarkedPresent);
            Assert.Equal(1, result.Unchanged);
            Assert.Equal(3, PunchesToday().Length);
        }

        [Theory]
        [InlineData("08:05", 8, 5)]
        [InlineData("8:05", 8, 5)]
        [InlineData("08:05:30", 8, 5)]
        public void Times_are_read_as_hours_and_minutes(string text, int h, int m)
        {
            var t = ClassAttendanceRules.ParseTime(text);
            Assert.Equal(h, t.Value.Hours);
            Assert.Equal(m, t.Value.Minutes);
        }

        [Theory]
        [InlineData("25:00")]
        [InlineData("abc")]
        [InlineData("")]
        public void Bad_times_are_rejected(string text) => Assert.Null(ClassAttendanceRules.ParseTime(text));

        [Fact]
        public void The_page_needs_a_login_and_saving_needs_the_anti_forgery_token()
        {
            // Who may open which class is decided per request (school-wide permission or a current
            // class teacher assignment) - see ClassTeacherAccessTests.
            Assert.NotNull(typeof(ClassAttendanceController).GetCustomAttribute<AuthorizeAttribute>());
            Assert.Null(typeof(ClassAttendanceController).GetCustomAttribute<AllowAnonymousAttribute>());

            var save = typeof(ClassAttendanceController).GetMethod(nameof(ClassAttendanceController.Save));
            Assert.NotNull(save.GetCustomAttribute<HttpPostAttribute>());
            Assert.NotNull(save.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
            Assert.All(typeof(ClassAttendanceController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
                m => Assert.Null(m.GetCustomAttribute<AllowAnonymousAttribute>()));
        }
    }
}
