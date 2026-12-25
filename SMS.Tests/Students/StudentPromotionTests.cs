using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.StudentPromotion;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS_App.ViewModels.StudentPromotions;
using Xunit;

namespace SMS.Tests.Students
{
    /// <summary>Students › Promotion: new session, class and roll; history kept; all or nothing.</summary>
    public class StudentPromotionTests
    {
        private const int S26 = 1, S27 = 2, Six = 6, Seven = 7, SevenA27 = 71, SevenA26 = 72;
        private const int Rahim = 101, Karim = 102, Salma = 103, Rina = 104, Old = 105;

        private readonly ApplicationDbContext _db;
        private readonly StudentPromotionManager _manager;

        public StudentPromotionTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);
            _db.AcademicSession.AddRange(new AcademicSession { Id = S26, Name = "2026", Status = true },
                                         new AcademicSession { Id = S27, Name = "2027", Status = true, CurrentSession = true });
            _db.AcademicClass.AddRange(new AcademicClass { Id = Six, Name = "Six", ClassSerial = 6, Status = true },
                                       new AcademicClass { Id = Seven, Name = "Seven", ClassSerial = 7, Status = true });
            _db.AcademicSection.AddRange(new AcademicSection { Id = SevenA27, Name = "A", AcademicClassId = Seven, AcademicSessionId = S27, Status = true },
                                         new AcademicSection { Id = SevenA26, Name = "A", AcademicClassId = Seven, AcademicSessionId = S26, Status = true });
            _db.Student.AddRange(Pupil(Rahim, "Rahim", 2606001), Pupil(Karim, "Karim", 2606002), Pupil(Salma, "Salma", 2606003),
                                 Pupil(Rina, "Rina", 2606004),
                                 // Already in class Seven of 2027 with roll 5.
                                 new Student { Id = Old, Name = "Old", ClassRoll = 2707005, AcademicSessionId = S27, AcademicClassId = Seven, Status = true, UniqueId = "105" });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();
            _manager = new StudentPromotionManager(new StudentPromotionRepository(_db));
        }

        private static Student Pupil(int id, string name, int roll) =>
            new() { Id = id, Name = name, ClassRoll = roll, AcademicSessionId = S26, AcademicClassId = Six, Status = true, UniqueId = id.ToString() };

        private static StudentPromotionRequest Request(params StudentPromotionItem[] items) => new()
        {
            FromSessionId = S26, FromClassId = Six, ToSessionId = S27, ToClassId = Seven, ToSectionId = SevenA27, Items = items.ToList()
        };

        private static StudentPromotionItem Item(int id, StudentPromotionAction action, int roll = 0) => new(id, action, roll);

        private Student Get(int id) => _db.Student.AsNoTracking().Single(s => s.Id == id);

        [Fact]
        public void Roll_rules()
        {
            Assert.Equal(2707001, StudentPromotionRules.BuildClassRoll("2027", 7, 1));
            Assert.Equal(2710123, StudentPromotionRules.BuildClassRoll("2026-2027", 10, 123));
            Assert.Null(StudentPromotionRules.BuildClassRoll("Next", 7, 1));
            Assert.Null(StudentPromotionRules.BuildClassRoll("2027", 7, 1000));
            Assert.Equal(1, StudentPromotionRules.RollPart(2706001));
            Assert.Equal(2027, StudentPromotionRules.SessionYear("2026-2027"));
            Assert.Null(StudentPromotionRules.SessionYear("Next year"));
        }

        [Fact]
        public async Task Promote_keep_leave_and_not_now_in_one_save()
        {
            var result = await _manager.PromoteAsync(Request(
                Item(Rahim, StudentPromotionAction.Promote, 1),
                Item(Karim, StudentPromotionAction.Repeat, 2),
                Item(Salma, StudentPromotionAction.Leave),
                Item(Rina, StudentPromotionAction.Skip, 4)), "admin");

            Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Message)));
            Assert.Equal((1, 1, 1), (result.Promoted, result.Repeated, result.Left));

            var rahim = Get(Rahim);
            Assert.Equal((S27, Seven, (int?)SevenA27, 2707001), (rahim.AcademicSessionId, rahim.AcademicClassId, rahim.AcademicSectionId, rahim.ClassRoll));
            Assert.Equal("101", rahim.UniqueId); // login id and attendance PIN never change

            var karim = Get(Karim);
            Assert.Equal((S27, Six, (int?)null, 2706002), (karim.AcademicSessionId, karim.AcademicClassId, karim.AcademicSectionId, karim.ClassRoll));

            var salma = Get(Salma);
            Assert.False(salma.Status);
            Assert.Equal((S26, Six, 2606003), (salma.AcademicSessionId, salma.AcademicClassId, salma.ClassRoll));
            Assert.Single(_db.StudentActivateHists.Where(h => h.StudentId == Salma && !h.IsActive && h.LastAction == "Leave"));

            Assert.Equal((S26, 2606004), (Get(Rina).AcademicSessionId, Get(Rina).ClassRoll));

            var history = _db.StudentClassHistories.ToList();
            Assert.Equal(3, history.Count);
            var h = history.Single(x => x.StudentId == Rahim);
            Assert.Equal((S26, Six, 2606001, StudentPromotionOutcome.Promoted), (h.AcademicSessionId, h.AcademicClassId, h.ClassRoll, h.Outcome));
            Assert.Equal(((int?)S27, (int?)Seven, (int?)2707001), (h.ToAcademicSessionId, h.ToAcademicClassId, h.ToClassRoll));
            Assert.Equal(StudentPromotionOutcome.Repeated, history.Single(x => x.StudentId == Karim).Outcome);
            var left = history.Single(x => x.StudentId == Salma);
            Assert.Equal(StudentPromotionOutcome.Left, left.Outcome);
            Assert.Null(left.ToClassRoll);

            // The history shows on the student's page, and Rina is still waiting in class Six.
            Assert.Single(await _manager.GetHistoryAsync(Rahim));
            Assert.Equal(new[] { Rina }, (await _manager.GetClassStudentsAsync(S26, Six, null)).Select(s => s.Id));
        }

        [Fact]
        public async Task Same_roll_twice_saves_nothing()
        {
            var result = await _manager.PromoteAsync(Request(
                Item(Rahim, StudentPromotionAction.Promote, 1),
                Item(Karim, StudentPromotionAction.Promote, 1)), "admin");
            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.StudentId == Karim && e.Message.StartsWith("Roll {0} is given to both"));
            Assert.Equal(2606001, Get(Rahim).ClassRoll);
            Assert.Empty(_db.StudentClassHistories);
        }

        [Fact]
        public async Task Roll_already_used_in_the_new_class_is_refused()
        {
            var result = await _manager.PromoteAsync(Request(Item(Rahim, StudentPromotionAction.Promote, 5)), "admin");
            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Message.Contains("already belongs to another student"));
            Assert.Equal(S26, Get(Rahim).AcademicSessionId);
        }

        [Fact]
        public async Task New_session_must_come_after_the_old_one()
        {
            var request = Request(Item(Rahim, StudentPromotionAction.Promote, 1));
            (request.FromSessionId, request.ToSessionId) = (S26, S26);
            Assert.Contains((await _manager.PromoteAsync(request, "admin")).Errors, e => e.Message.StartsWith("The new session must be different"));

            _db.Student.Add(new Student { Id = 200, Name = "Late", ClassRoll = 2706009, AcademicSessionId = S27, AcademicClassId = Six, Status = true, UniqueId = "200" });
            _db.SaveChanges();
            var back = new StudentPromotionRequest { FromSessionId = S27, FromClassId = Six, ToSessionId = S26, ToClassId = Seven, Items = { Item(200, StudentPromotionAction.Promote, 9) } };
            Assert.Contains((await _manager.PromoteAsync(back, "admin")).Errors, e => e.Message.StartsWith("The new session must come after"));
        }

        [Fact]
        public async Task Section_must_belong_to_the_new_class_and_session()
        {
            var request = Request(Item(Rahim, StudentPromotionAction.Promote, 1));
            request.ToSectionId = SevenA26; // class Seven, but of 2026
            Assert.Contains((await _manager.PromoteAsync(request, "admin")).Errors, e => e.Message.StartsWith("Section {0} is not a section"));
        }

        [Fact]
        public async Task Promoting_into_the_same_class_or_nobody_is_refused()
        {
            var same = Request(Item(Rahim, StudentPromotionAction.Promote, 1));
            same.ToClassId = Six;
            Assert.Contains((await _manager.PromoteAsync(same, "admin")).Errors, e => e.Message.StartsWith("Promote to a different class"));
            Assert.Contains((await _manager.PromoteAsync(Request(Item(Rahim, StudentPromotionAction.Skip)), "admin")).Errors,
                e => e.Message.StartsWith("Choose at least one student"));
        }

        [Fact]
        public async Task A_student_not_in_the_class_any_more_is_refused()
        {
            var result = await _manager.PromoteAsync(Request(Item(Old, StudentPromotionAction.Promote, 8)), "admin");
            Assert.Contains(result.Errors, e => e.Message.StartsWith("A student in the list is no longer active"));
        }

        [Fact]
        public async Task A_student_is_recorded_once_per_session()
        {
            _db.StudentClassHistories.Add(new StudentClassHistory { StudentId = Rahim, AcademicSessionId = S26, AcademicClassId = Six, ClassRoll = 2606001, Outcome = StudentPromotionOutcome.Repeated });
            _db.SaveChanges();
            var result = await _manager.PromoteAsync(Request(Item(Rahim, StudentPromotionAction.Promote, 1)), "admin");
            Assert.Contains(result.Errors, e => e.Message.Contains("already has a promotion recorded"));
        }

        [Fact]
        public void Default_sessions_and_next_class()
        {
            var sessions = new List<AcademicSession> { new() { Id = 1, Name = "2025" }, new() { Id = 2, Name = "2026" }, new() { Id = 3, Name = "2027" } };
            Assert.Equal((2, 3), StudentPromotionDefaults.Sessions(sessions, 2)); // new session exists: current → next
            Assert.Equal((2, 3), StudentPromotionDefaults.Sessions(sessions, 3)); // new session already current: previous → current
            var classes = new List<AcademicClass> { new() { Id = 6, ClassSerial = 6, Status = true }, new() { Id = 8, ClassSerial = 8, Status = true }, new() { Id = 7, ClassSerial = 7, Status = false } };
            Assert.Equal(8, StudentPromotionDefaults.NextClass(classes, 6)); // inactive class skipped
            Assert.Equal(0, StudentPromotionDefaults.NextClass(classes, 8));
        }
    }
}
