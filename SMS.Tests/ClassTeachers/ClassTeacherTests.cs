using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.ClassAttendance;
using SMS.BLL.Managers.ClassTeachers;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS_App;
using SMS_App.Controllers;
using SMS_App.Utilities.ClassTeachers;
using Xunit;

namespace SMS.Tests.ClassTeachers
{
    /// <summary>Class teacher assignments: time-bound, history kept, one current teacher, scoped attendance access.</summary>
    public class ClassTeacherTests
    {
        private static readonly DateTime Day1 = new(2026, 12, 1);
        private static readonly DateTime Day2 = new(2026, 12, 5);
        private const int Six = 6, Seven = 7, SixA = 61, SixB = 62, SevenA = 71;
        private const int Rahim = 101, Karim = 102, Salma = 103, Gone = 104;

        private readonly ApplicationDbContext _db;
        private readonly ClassTeacherManager _manager;

        public ClassTeacherTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);
            _db.AcademicClass.AddRange(new AcademicClass { Id = Six, Name = "Six", ClassSerial = 6, Status = true },
                                       new AcademicClass { Id = Seven, Name = "Seven", ClassSerial = 7, Status = true });
            _db.AcademicSection.AddRange(new AcademicSection { Id = SixA, Name = "A", AcademicClassId = Six, Status = true },
                                         new AcademicSection { Id = SixB, Name = "B", AcademicClassId = Six, Status = true },
                                         new AcademicSection { Id = SevenA, Name = "A", AcademicClassId = Seven, Status = true });
            _db.Designation.Add(new Designation { Id = 1, DesignationName = "Assistant Teacher" });
            _db.Employee.AddRange(Emp(Rahim, "Rahim"), Emp(Karim, "Karim"), Emp(Salma, "Salma"), Emp(Gone, "Gone", active: false));
            _db.SaveChanges();
            _db.ChangeTracker.Clear();
            _manager = new ClassTeacherManager(new ClassTeacherAssignmentRepository(_db));
        }

        private static Employee Emp(int id, string name, bool active = true) =>
            new() { Id = id, EmployeeName = name, EmployeeNameBangla = name, Status = active, DesignationId = 1 };

        private Task<ClassTeacherResult> Assign(int classId, int? sectionId, int employeeId, bool manage = true, DateTime? day = null, string note = null) =>
            _manager.AssignAsync(new ClassTeacherAssignRequest
            {
                ClassId = classId, SectionId = sectionId, EmployeeId = employeeId, CanManageAttendance = manage, Note = note
            }, day ?? Day1, "admin-1");

        private ClassTeacherAssignment[] Rows() => _db.ClassTeacherAssignments.AsNoTracking().OrderBy(a => a.Id).ToArray();

        // ---------------- assignment rules ----------------

        [Fact]
        public async Task A_teacher_can_be_assigned_to_a_whole_class()
        {
            var result = await Assign(Seven, null, Rahim, note: "Start of year");

            Assert.True(result.Succeeded);
            Assert.Equal(ClassTeacherManager.OutcomeAssigned, result.Outcome);
            var row = Assert.Single(Rows());
            Assert.Null(row.AcademicSectionId);
            Assert.Null(row.EndDate);
            Assert.Equal(Day1, row.StartDate);
            Assert.Equal("admin-1", row.CreatedBy);
            Assert.Equal("Start of year", row.Note);
        }

        [Fact]
        public async Task Each_section_can_have_its_own_teacher_and_one_teacher_can_hold_several()
        {
            Assert.True((await Assign(Six, SixA, Rahim)).Succeeded);
            Assert.True((await Assign(Six, SixB, Karim)).Succeeded);
            Assert.True((await Assign(Seven, SevenA, Rahim)).Succeeded);   // Rahim: two sections in two classes

            var current = await _manager.GetCurrentForEmployeeAsync(Rahim);
            Assert.Equal(new[] { SixA, SevenA }, current.Select(c => c.SectionId.Value).OrderBy(i => i));
            Assert.Equal(3, (await _manager.GetCurrentAsync()).Count);
        }

        [Fact]
        public async Task Replacing_a_teacher_closes_the_old_period_and_keeps_it()
        {
            await Assign(Six, SixA, Rahim, day: Day1);

            var result = await Assign(Six, SixA, Karim, day: Day2);

            Assert.Equal(ClassTeacherManager.OutcomeReplaced, result.Outcome);
            var rows = Rows();
            Assert.Equal(2, rows.Length);
            Assert.Equal(Rahim, rows[0].EmployeeId);
            Assert.Equal(Day2, rows[0].EndDate);
            Assert.Equal(ClassTeacherEndReasons.Replaced, rows[0].EndReason);
            Assert.Equal("admin-1", rows[0].EndedBy);
            Assert.Equal(Karim, rows[1].EmployeeId);
            Assert.Null(rows[1].EndDate);
            Assert.Equal(Day2, rows[1].StartDate);
            Assert.Single(rows, r => r.EndDate == null);
        }

        [Fact]
        public async Task Changing_the_attendance_permission_starts_a_new_period_for_the_same_teacher()
        {
            await Assign(Six, SixA, Rahim, manage: true, day: Day1);

            var result = await Assign(Six, SixA, Rahim, manage: false, day: Day2);

            Assert.Equal(ClassTeacherManager.OutcomePermissionChanged, result.Outcome);
            var history = await _manager.GetHistoryAsync(Six, SixA, null);
            Assert.Equal(2, history.Count);
            Assert.Contains(history, h => h.IsCurrent && !h.CanManageAttendance && h.EmployeeId == Rahim);
            Assert.Contains(history, h => !h.IsCurrent && h.CanManageAttendance && h.EndReason == ClassTeacherEndReasons.PermissionChanged);
        }

        [Fact]
        public async Task Saving_the_same_teacher_and_setting_again_changes_nothing()
        {
            await Assign(Six, SixA, Rahim);

            var result = await Assign(Six, SixA, Rahim);

            Assert.False(result.Succeeded);
            Assert.Single(Rows());
        }

        [Fact]
        public async Task Removing_a_teacher_ends_the_period_without_deleting_it()
        {
            await Assign(Six, SixA, Rahim, day: Day1);

            var result = await _manager.RemoveAsync(Six, SixA, "Left the school", Day2, "admin-2");

            Assert.True(result.Succeeded);
            var row = Assert.Single(Rows());
            Assert.Equal(Day2, row.EndDate);
            Assert.Equal(ClassTeacherEndReasons.Removed, row.EndReason);
            Assert.Equal("admin-2", row.EndedBy);
            Assert.Contains("Left the school", row.Note);
            Assert.Empty(await _manager.GetCurrentAsync());
            Assert.False((await _manager.RemoveAsync(Six, SixA, null, Day2, "admin-2")).Succeeded);
        }

        [Fact]
        public async Task A_period_that_starts_and_ends_the_same_day_is_one_day_long()
        {
            await Assign(Six, SixA, Rahim, day: Day1);
            await Assign(Six, SixA, Karim, day: Day1);

            var closed = Rows().Single(r => r.EmployeeId == Rahim);
            Assert.Equal(Day1, closed.StartDate);
            Assert.Equal(Day1, closed.EndDate);
        }

        [Fact]
        public async Task A_whole_class_teacher_and_section_teachers_never_coexist()
        {
            await Assign(Six, SixA, Rahim);
            var wholeClass = await Assign(Six, null, Karim);
            Assert.False(wholeClass.Succeeded);

            await Assign(Seven, null, Karim);
            var section = await Assign(Seven, SevenA, Rahim);
            Assert.False(section.Succeeded);

            Assert.Equal(2, Rows().Length);
        }

        [Fact]
        public async Task After_removing_the_section_teachers_the_class_can_get_one_teacher()
        {
            await Assign(Six, SixA, Rahim);
            await _manager.RemoveAsync(Six, SixA, null, Day1, "admin-1");

            Assert.True((await Assign(Six, null, Karim)).Succeeded);
        }

        [Theory]
        [InlineData(Gone, null, "not an active employee")]
        [InlineData(Rahim, SevenA, "does not belong")]
        public async Task Invalid_teachers_and_sections_are_refused(int employeeId, int? sectionId, string expected)
        {
            var result = await Assign(Six, sectionId, employeeId);

            Assert.False(result.Succeeded);
            Assert.Contains(expected, result.Error);
            Assert.Empty(Rows());
        }

        [Fact]
        public async Task A_note_longer_than_500_characters_is_refused()
        {
            Assert.False((await Assign(Six, SixA, Rahim, note: new string('x', 501))).Succeeded);
            Assert.Empty(Rows());
        }

        // ---------------- access scope ----------------

        private static ClassTeacherAssignmentInfo Info(int classId, int? sectionId, bool manage) =>
            new() { ClassId = classId, SectionId = sectionId, CanManageAttendance = manage };

        [Fact]
        public void A_section_teacher_sees_only_their_section()
        {
            var scope = new AttendanceScope(false, false, new[] { Info(Six, SixA, manage: true) });

            Assert.True(scope.CanView(Six, SixA));
            Assert.True(scope.CanManage(Six, SixA));
            Assert.False(scope.CanView(Six, SixB));
            Assert.False(scope.CanView(Six, null));     // not the "all sections" view of the class
            Assert.False(scope.CanView(Seven, null));
        }

        [Fact]
        public void A_whole_class_teacher_sees_every_section_of_that_class()
        {
            var scope = new AttendanceScope(false, false, new[] { Info(Six, null, manage: false) });

            Assert.True(scope.CanView(Six, null));
            Assert.True(scope.CanView(Six, SixB));
            Assert.False(scope.CanManage(Six, SixB));    // attendance management is off
            Assert.False(scope.CanView(Seven, SevenA));
        }

        [Fact]
        public void View_all_sees_every_class_but_cannot_change_it()
        {
            // The "Create Attendance" permission grants view-all, not manage-all.
            var scope = new AttendanceScope(viewAll: true, manageAll: false, Array.Empty<ClassTeacherAssignmentInfo>());
            Assert.True(scope.CanView(Six, null));
            Assert.True(scope.CanView(Seven, SevenA));
            Assert.False(scope.CanManage(Seven, SevenA));
        }

        [Fact]
        public void Manage_all_covers_everything()
        {
            // Admin / super-admin with the setting on.
            var scope = new AttendanceScope(viewAll: false, manageAll: true, Array.Empty<ClassTeacherAssignmentInfo>());
            Assert.True(scope.CanManage(Seven, SevenA));
            Assert.True(scope.CanView(Six, null));
        }

        [Fact]
        public void No_assignment_no_access()
        {
            Assert.False(AttendanceScope.None.HasAny);
            Assert.False(AttendanceScope.None.CanView(Six, SixA));
        }

        // ---------------- class attendance enforces the scope on the server ----------------

        private sealed class FixedAccess : IClassTeacherAccess
        {
            private readonly AttendanceScope _scope;
            public FixedAccess(AttendanceScope scope) => _scope = scope;
            public Task<AttendanceScope> GetAttendanceScopeAsync(ClaimsPrincipal user) => Task.FromResult(_scope);
            public Task<IReadOnlyList<ClassTeacherAssignmentInfo>> GetMyAssignmentsAsync(ClaimsPrincipal user) =>
                Task.FromResult(_scope.Assignments);
        }

        private sealed class KeyLocalizer : IStringLocalizer<SharedResource>
        {
            public LocalizedString this[string name] => new(name, name);
            public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(name, arguments));
            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Array.Empty<LocalizedString>();
        }

        private sealed class NoClasses : IAcademicClassManager
        {
            public Task<IReadOnlyCollection<AcademicClass>> GetAllAsync() =>
                Task.FromResult<IReadOnlyCollection<AcademicClass>>(new[] { new AcademicClass { Id = Six, Name = "Six", Status = true }, new AcademicClass { Id = Seven, Name = "Seven", Status = true } });
            // Unused by the class attendance controller.
            public Task<bool> GetByName(string entityName) => throw new NotImplementedException();
            public Task<AcademicClass> GetByIdAsync(int id) => throw new NotImplementedException();
            public AcademicClass GetById(int id) => throw new NotImplementedException();
            public Task<bool> AddAsync(AcademicClass entity) => throw new NotImplementedException();
            public Task<bool> AddRangeAsync(IReadOnlyCollection<AcademicClass> entities) => throw new NotImplementedException();
            public Task<bool> UpdateAsync(AcademicClass entity) => throw new NotImplementedException();
            public Task<bool> RemoveAsync(AcademicClass entity) => throw new NotImplementedException();
            public Task<bool> IsExistByIdAsync(int id) => throw new NotImplementedException();
            public Task<bool> IsExistAsync(AcademicClass entity) => throw new NotImplementedException();
            public Task<bool> SaveAfterAddAsync() => throw new NotImplementedException();
            public bool AddWithoutSave(AcademicClass entity) => throw new NotImplementedException();
            public Task<AcademicClass> FindAsync(System.Linq.Expressions.Expression<Func<AcademicClass, bool>> predicate) => throw new NotImplementedException();
            public Task<List<AcademicClass>> FindAllAsync(System.Linq.Expressions.Expression<Func<AcademicClass, bool>> predicate) => throw new NotImplementedException();
        }

        private static readonly DateTime Now = new(2026, 12, 2, 10, 0, 0);

        private ClassAttendanceController AttendanceController(AttendanceScope scope)
        {
            var manager = new ClassAttendanceManager(new AttendanceMachineRepository(_db));
            return new ClassAttendanceController(manager, new NoClasses(), null, null, new FixedAccess(scope), new KeyLocalizer(),
                NullLogger<ClassAttendanceController>.Instance, () => Now)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        private static int? Status(IActionResult r) => r switch
        {
            ObjectResult o => o.StatusCode ?? 200,
            JsonResult => 200,
            ForbidResult => 403,
            _ => null
        };

        [Fact]
        public async Task A_teacher_cannot_load_another_class_through_the_api()
        {
            var controller = AttendanceController(new AttendanceScope(false, false, new[] { Info(Six, SixA, true) }));

            Assert.Equal(403, Status(await controller.Students(Seven, SevenA, null)));
            Assert.Equal(403, Status(await controller.Students(Six, SixB, null)));
            Assert.Equal(200, Status(await controller.Students(Six, SixA, null)));
        }

        [Fact]
        public async Task A_view_only_teacher_cannot_save_even_with_a_hand_made_request()
        {
            var controller = AttendanceController(new AttendanceScope(false, false, new[] { Info(Six, SixA, manage: false) }));

            var result = await controller.Save(new ManualAttendanceRequest
            {
                ClassId = Six, SectionId = SixA, Date = Now.ToString("yyyy-MM-dd"),
                Changes = { new ManualAttendanceChange { StudentId = 1, Present = true } }
            });

            Assert.Equal(403, Status(result));
            Assert.Empty(_db.Tran_MachineRawPunch);
        }

        [Fact]
        public async Task A_removed_teacher_loses_access_on_the_next_request()
        {
            var controller = AttendanceController(AttendanceScope.None);

            Assert.Equal(403, Status(await controller.Index(Six, SixA)));
            Assert.Equal(403, Status(await controller.Students(Six, SixA, null)));
            Assert.Equal(403, Status(await controller.Save(new ManualAttendanceRequest { ClassId = Six, SectionId = SixA, Date = Now.ToString("yyyy-MM-dd") })));
        }

        [Fact]
        public async Task Earlier_days_are_view_only_and_future_days_are_refused()
        {
            var controller = AttendanceController(new AttendanceScope(false, false, new[] { Info(Six, SixA, manage: true) }));

            var past = Assert.IsType<JsonResult>(await controller.Students(Six, SixA, "2026-11-30"));
            Assert.False((bool)past.Value.GetType().GetProperty("canManage").GetValue(past.Value));
            var today = Assert.IsType<JsonResult>(await controller.Students(Six, SixA, null));
            Assert.True((bool)today.Value.GetType().GetProperty("canManage").GetValue(today.Value));
            Assert.Equal(400, Status(await controller.Students(Six, SixA, "2026-12-03")));
        }

        [Fact]
        public void Only_admins_with_the_class_teacher_permissions_can_manage_assignments()
        {
            string PolicyOf(string action, params Type[] args) =>
                typeof(ClassTeachersController).GetMethod(action, args).GetCustomAttribute<AuthorizeAttribute>()?.Policy;

            Assert.Equal("IndexClassTeachersPolicy", PolicyOf(nameof(ClassTeachersController.Index)));
            Assert.Equal("IndexClassTeachersPolicy", PolicyOf(nameof(ClassTeachersController.History), typeof(int?), typeof(int?), typeof(int?)));
            Assert.Equal("ManageClassTeachersPolicy", PolicyOf(nameof(ClassTeachersController.Assign), typeof(int), typeof(int?)));
            Assert.Equal("ManageClassTeachersPolicy", PolicyOf(nameof(ClassTeachersController.Assign), typeof(SMS_App.ViewModels.ClassTeachers.ClassTeacherAssignVM)));
            Assert.Equal("ManageClassTeachersPolicy", PolicyOf(nameof(ClassTeachersController.Remove), typeof(int), typeof(int?), typeof(string)));
            foreach (var post in typeof(ClassTeachersController).GetMethods().Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null))
                Assert.NotNull(post.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
        }
    }
}
