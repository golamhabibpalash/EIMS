using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using Xunit;

namespace SMS.Tests.Exams
{
    /// <summary>
    /// The exam group page flags a processed result as out of date when an exam or mark of
    /// that class changed after processing (a subject added later was silently left out).
    /// </summary>
    public class ResultOutOfDateTests
    {
        private const int GroupId = 12;
        private const int Ten = 10, Nine = 9;
        private static readonly DateTime Processed = new(2026, 12, 12, 15, 35, 0);

        private readonly ApplicationDbContext _db;
        private readonly ExamResultRepository _repository;

        public ResultOutOfDateTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);
            _repository = new ExamResultRepository(_db);
        }

        private void Exam(int id, int classId, DateTime created, DateTime? edited = null, DateTime? markAt = null)
        {
            _db.AcademicExams.Add(new AcademicExam
            {
                Id = id, AcademicExamGroupId = GroupId, AcademicClassId = classId, AcademicSubjectId = id,
                TotalMarks = 100, CreatedAt = created, EditedAt = edited ?? DateTime.MinValue
            });
            if (markAt != null)
                _db.AcademicExamDetails.Add(new AcademicExamDetail { AcademicExamId = id, StudentId = 1, CreatedAt = markAt.Value, EditedAt = DateTime.MinValue });
        }

        private void Result(int classId, DateTime at) =>
            _db.ExamResults.Add(new ExamResult { AcademicExamGroupId = GroupId, AcademicClassId = classId, StudentId = 1, CreatedAt = at });

        [Fact]
        public async Task Unprocessed_classes_are_not_listed()
        {
            Exam(1, Ten, Processed.AddDays(-1));
            await _db.SaveChangesAsync();

            Assert.Empty(await _repository.GetProcessedResultStatusAsync(GroupId));
        }

        [Fact]
        public async Task A_result_with_nothing_changed_since_is_up_to_date()
        {
            Exam(1, Ten, Processed.AddDays(-1), markAt: Processed.AddMinutes(-5));
            Result(Ten, Processed);
            await _db.SaveChangesAsync();

            var status = await _repository.GetProcessedResultStatusAsync(GroupId);

            Assert.False(status[Ten]);
        }

        [Fact]
        public async Task An_exam_added_after_processing_makes_only_that_class_out_of_date()
        {
            Exam(1, Ten, Processed.AddDays(-1));
            Exam(2, Ten, Processed.AddHours(1));       // Biology added later the same day
            Exam(3, Nine, Processed.AddDays(-1));
            Result(Ten, Processed);
            Result(Nine, Processed);
            await _db.SaveChangesAsync();

            var status = await _repository.GetProcessedResultStatusAsync(GroupId);

            Assert.True(status[Ten]);
            Assert.False(status[Nine]);
        }

        [Fact]
        public async Task A_mark_changed_or_an_exam_edited_after_processing_is_out_of_date()
        {
            Exam(1, Ten, Processed.AddDays(-1), markAt: Processed.AddMinutes(10));
            Exam(2, Nine, Processed.AddDays(-1), edited: Processed.AddMinutes(10));
            Result(Ten, Processed);
            Result(Nine, Processed);
            await _db.SaveChangesAsync();

            var status = await _repository.GetProcessedResultStatusAsync(GroupId);

            Assert.True(status[Ten]);
            Assert.True(status[Nine]);
        }
    }
}
