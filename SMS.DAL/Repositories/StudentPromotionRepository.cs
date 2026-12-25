using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class StudentPromotionRepository : Repository<StudentClassHistory>, IStudentPromotionRepository
    {
        public StudentPromotionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<AcademicSession> GetSessionAsync(int id) => _context.AcademicSession.FirstOrDefaultAsync(s => s.Id == id);
        public Task<AcademicClass> GetClassAsync(int id) => _context.AcademicClass.FirstOrDefaultAsync(c => c.Id == id);
        public Task<AcademicSection> GetSectionAsync(int id) => _context.AcademicSection.FirstOrDefaultAsync(s => s.Id == id);

        public Task<List<Student>> GetClassStudentsAsync(int sessionId, int classId, int? sectionId) =>
            _context.Student
                .Where(s => s.Status && s.AcademicSessionId == sessionId && s.AcademicClassId == classId
                            && (sectionId == null || s.AcademicSectionId == sectionId))
                .OrderBy(s => s.ClassRoll)
                .ToListAsync();

        public Task<List<Student>> GetStudentsForUpdateAsync(ICollection<int> studentIds) =>
            _context.Student.AsTracking().Where(s => studentIds.Contains(s.Id)).ToListAsync();

        public async Task<Dictionary<int, int>> GetRollOwnersAsync(ICollection<int> classRolls)
        {
            var owners = await _context.Student
                .Where(s => classRolls.Contains(s.ClassRoll))
                .Select(s => new { s.ClassRoll, s.Id })
                .ToListAsync();
            return owners.GroupBy(o => o.ClassRoll).ToDictionary(g => g.Key, g => g.First().Id);
        }

        public async Task<HashSet<int>> GetStudentsWithHistoryAsync(ICollection<int> studentIds, int sessionId) =>
            (await _context.StudentClassHistories
                .Where(h => h.AcademicSessionId == sessionId && studentIds.Contains(h.StudentId))
                .Select(h => h.StudentId)
                .ToListAsync()).ToHashSet();

        public Task<List<StudentClassHistory>> GetHistoryAsync(int studentId) =>
            _context.StudentClassHistories
                .Where(h => h.StudentId == studentId)
                .OrderByDescending(h => h.CreatedAt).ThenByDescending(h => h.Id)
                .ToListAsync();

        public void AddHistory(IEnumerable<StudentClassHistory> rows) => _context.StudentClassHistories.AddRange(rows);

        public void AddActivation(StudentActivateHist row) => _context.StudentActivateHists.Add(row);

        public Task SaveAsync() => _context.SaveChangesAsync();

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit)
        {
            // EnableRetryOnFailure is on, so a bare BeginTransaction throws; run inside the execution strategy.
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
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
    }
}
