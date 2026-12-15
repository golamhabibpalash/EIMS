using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class ExamResultRepository:Repository<ExamResult>,IExamResultRepository
    {
        private readonly ApplicationDbContext _dbContext;
        public ExamResultRepository(ApplicationDbContext context):base(context)
        {
            _dbContext = context;
        }

        public async Task<List<ExamResult>> GetExamResultsByExamGroupNClassId(int examGroupId, int classId)
        {
            List<ExamResult> examResults = new List<ExamResult>();
            try
            {
                examResults = await _dbContext
                    .ExamResults
                    .Include(s => s.ExamResultDetails)
                        .ThenInclude(m => m.AcademicSubject)
                    .Include(s => s.Student)
                        .ThenInclude(s => s.AcademicClass)
                     .Include(s => s.Student.Gender)
                     .Include(s => s.Student.AcademicSection)
                    .Where(s => s.AcademicExamGroupId == examGroupId && s.AcademicClassId == classId)
                    .ToListAsync();
            }
            catch (Exception)
            {

                throw;
            }
            return examResults;
        }

        public bool IsResultProcessedAsync(int examGroupId, int classId)
        {
            bool isExist = _dbContext.ExamResults.Any(s => s.AcademicExamGroupId == examGroupId && s.AcademicClassId == classId);
            return isExist;
        }

        public async Task<bool> DeleteByGroupAndClassAsync(int groupId, int classId)
        {
            var results = await _dbContext.ExamResults
                .Include(r => r.ExamResultDetails)
                .Where(r => r.AcademicExamGroupId == groupId && r.AcademicClassId == classId)
                .ToListAsync();

            if (!results.Any()) return false;

            var details = results.SelectMany(r => r.ExamResultDetails).ToList();
            if (details.Any())
            {
                _dbContext.ExamResultDetails.RemoveRange(details);
            }
            _dbContext.ExamResults.RemoveRange(results);
            return await _dbContext.SaveChangesAsync() > 0;
        }

        public async Task<Dictionary<int, bool>> GetProcessedResultStatusAsync(int examGroupId)
        {
            // When each class's result was processed (all rows of one run share roughly that time).
            var processedAt = await _dbContext.ExamResults
                .Where(r => r.AcademicExamGroupId == examGroupId)
                .GroupBy(r => r.AcademicClassId)
                .Select(g => new { ClassId = g.Key, At = g.Min(r => r.CreatedAt) })
                .ToDictionaryAsync(x => x.ClassId, x => x.At);
            if (processedAt.Count == 0) return new Dictionary<int, bool>();

            // Latest change to the class's exams (added, edited, students added) ...
            var examChanges = await _dbContext.AcademicExams
                .Where(e => e.AcademicExamGroupId == examGroupId)
                .GroupBy(e => e.AcademicClassId)
                .Select(g => new { ClassId = g.Key, Created = g.Max(e => e.CreatedAt), Edited = g.Max(e => e.EditedAt) })
                .ToListAsync();
            // ... and to their marks.
            var markChanges = await _dbContext.AcademicExamDetails
                .Where(d => d.AcademicExam.AcademicExamGroupId == examGroupId)
                .GroupBy(d => d.AcademicExam.AcademicClassId)
                .Select(g => new { ClassId = g.Key, Created = g.Max(d => d.CreatedAt), Edited = g.Max(d => d.EditedAt) })
                .ToListAsync();

            var lastChange = new Dictionary<int, DateTime>();
            void Note(int classId, DateTime at)
            {
                if (!lastChange.TryGetValue(classId, out var current) || at > current) lastChange[classId] = at;
            }
            foreach (var c in examChanges) { Note(c.ClassId, c.Created); Note(c.ClassId, c.Edited); }
            foreach (var c in markChanges) { Note(c.ClassId, c.Created); Note(c.ClassId, c.Edited); }

            return processedAt.ToDictionary(
                p => p.Key,
                p => lastChange.TryGetValue(p.Key, out var changed) && changed > p.Value);
        }

        public async Task<Dictionary<(int ExamGroupId, int ClassId), bool>> GetResultProcessedStatusBulkAsync(IEnumerable<(int ExamGroupId, int ClassId)> examGroupAndClassPairs)
        {
            var pairs = examGroupAndClassPairs.ToList();
            if (!pairs.Any()) return new Dictionary<(int, int), bool>();

            var existingPairs = await _dbContext.ExamResults
                .Select(s => new { s.AcademicExamGroupId, s.AcademicClassId })
                .ToListAsync();

            var existingSet = existingPairs
                .Select(s => (s.AcademicExamGroupId, s.AcademicClassId))
                .ToHashSet();

            return pairs.ToDictionary(p => p, p => existingSet.Contains(p));
        }

    }
}
