using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class ClassTeacherAssignmentRepository : Repository<ClassTeacherAssignment>, IClassTeacherAssignmentRepository
    {
        public ClassTeacherAssignmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public async Task<List<ClassTeacherAssignmentInfo>> GetInfoAsync(bool currentOnly, int? classId = null, int? sectionId = null, int? employeeId = null)
        {
            var query = _context.ClassTeacherAssignments.AsQueryable();
            if (currentOnly) query = query.Where(a => a.EndDate == null);
            if (classId.HasValue) query = query.Where(a => a.AcademicClassId == classId.Value);
            if (sectionId.HasValue) query = query.Where(a => a.AcademicSectionId == sectionId.Value);
            if (employeeId.HasValue) query = query.Where(a => a.EmployeeId == employeeId.Value);

            return await query
                .OrderBy(a => a.AcademicClass.ClassSerial)
                .ThenBy(a => a.AcademicSection.Name)
                .ThenByDescending(a => a.StartDate)
                .ThenByDescending(a => a.Id)
                .Select(a => new ClassTeacherAssignmentInfo
                {
                    Id = a.Id,
                    ClassId = a.AcademicClassId,
                    ClassName = a.AcademicClass.Name,
                    ClassSerial = a.AcademicClass.ClassSerial,
                    SectionId = a.AcademicSectionId,
                    SectionName = a.AcademicSection.Name,
                    EmployeeId = a.EmployeeId,
                    EmployeeName = a.Employee.EmployeeName,
                    Designation = a.Employee.Designation.DesignationName,
                    CanManageAttendance = a.CanManageAttendance,
                    StartDate = a.StartDate,
                    EndDate = a.EndDate,
                    EndReason = a.EndReason,
                    Note = a.Note,
                    CreatedBy = a.CreatedBy,
                    EndedBy = a.EndedBy
                })
                .ToListAsync();
        }

        public Task<List<ClassTeacherAssignment>> GetCurrentOfClassForUpdateAsync(int classId) =>
            _context.ClassTeacherAssignments
                .AsTracking()
                .Where(a => a.AcademicClassId == classId && a.EndDate == null)
                .ToListAsync();

        public Task<bool> ClassExistsAsync(int classId) =>
            _context.AcademicClass.AnyAsync(c => c.Id == classId);

        public Task<bool> SectionBelongsToClassAsync(int sectionId, int classId) =>
            _context.AcademicSection.AnyAsync(s => s.Id == sectionId && s.AcademicClassId == classId);

        public Task<bool> EmployeeIsActiveAsync(int employeeId) =>
            _context.Employee.AnyAsync(e => e.Id == employeeId && e.Status);

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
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

        public async Task SaveChangesAsync(IEnumerable<ClassTeacherAssignment> adds)
        {
            _context.ClassTeacherAssignments.AddRange(adds);
            await _context.SaveChangesAsync();
        }
    }
}
