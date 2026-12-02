using Microsoft.EntityFrameworkCore;
using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.ClassTeachers
{
    /// <summary>
    /// Class teacher assignment as a time-bound relationship.
    /// - A period is a row; it is closed (EndDate, EndReason, EndedBy) but never edited otherwise
    ///   or deleted, so the history stays complete.
    /// - Replacing the teacher, or switching attendance management on/off, closes the current
    ///   period and opens a new one; removing only closes it.
    /// - A class has either one whole-class teacher or teachers per section, never both at once.
    /// - At most one current period per class / section (also enforced by unique indexes; changes
    ///   run in a serializable transaction so two admins cannot both win).
    /// </summary>
    public class ClassTeacherManager : IClassTeacherManager
    {
        public const string OutcomeAssigned = "Assigned";
        public const string OutcomeReplaced = "Replaced";
        public const string OutcomePermissionChanged = "PermissionChanged";
        public const string OutcomeRemoved = "Removed";

        private const int NoteMaxLength = 500;

        private readonly IClassTeacherAssignmentRepository _repository;

        public ClassTeacherManager(IClassTeacherAssignmentRepository repository)
        {
            _repository = repository;
        }

        public Task<List<ClassTeacherAssignmentInfo>> GetCurrentAsync() => _repository.GetInfoAsync(currentOnly: true);

        public Task<List<ClassTeacherAssignmentInfo>> GetCurrentForEmployeeAsync(int employeeId) =>
            _repository.GetInfoAsync(currentOnly: true, employeeId: employeeId);

        public Task<List<ClassTeacherAssignmentInfo>> GetHistoryAsync(int? classId, int? sectionId, int? employeeId) =>
            _repository.GetInfoAsync(currentOnly: false, classId, sectionId, employeeId);

        public async Task<ClassTeacherResult> AssignAsync(ClassTeacherAssignRequest request, DateTime today, string userId)
        {
            if (request == null || request.ClassId <= 0)
                return ClassTeacherResult.Fail("Select a class.");
            if (request.EmployeeId <= 0)
                return ClassTeacherResult.Fail("Select a teacher.");
            var note = Clean(request.Note);
            if (note?.Length > NoteMaxLength)
                return ClassTeacherResult.Fail("Keep the note under 500 characters.");

            var invalid = await ValidateTargetAsync(request.ClassId, request.SectionId);
            if (invalid != null) return invalid;
            if (!await _repository.EmployeeIsActiveAsync(request.EmployeeId))
                return ClassTeacherResult.Fail("The selected teacher is not an active employee.");

            var day = today.Date;
            return await RunAsync(async () =>
            {
                var currentOfClass = await _repository.GetCurrentOfClassForUpdateAsync(request.ClassId);

                var conflict = Conflict(currentOfClass, request.SectionId);
                if (conflict != null) return conflict;

                var current = currentOfClass.SingleOrDefault(a => a.AcademicSectionId == request.SectionId);
                string outcome;
                if (current == null)
                {
                    outcome = OutcomeAssigned;
                }
                else if (current.EmployeeId == request.EmployeeId)
                {
                    if (current.CanManageAttendance == request.CanManageAttendance)
                        return ClassTeacherResult.Fail("This teacher is already the class teacher with the same attendance setting.");
                    Close(current, ClassTeacherEndReasons.PermissionChanged, day, userId);
                    outcome = OutcomePermissionChanged;
                }
                else
                {
                    Close(current, ClassTeacherEndReasons.Replaced, day, userId);
                    outcome = OutcomeReplaced;
                }

                // Close first, then insert: the unique "one current" index must never see two
                // current rows, whatever order a single SaveChanges would send them in.
                if (current != null)
                    await _repository.SaveChangesAsync(Array.Empty<ClassTeacherAssignment>());

                var now = DateTime.Now;
                await _repository.SaveChangesAsync(new[]
                {
                    new ClassTeacherAssignment
                    {
                        AcademicClassId = request.ClassId,
                        AcademicSectionId = request.SectionId,
                        EmployeeId = request.EmployeeId,
                        CanManageAttendance = request.CanManageAttendance,
                        StartDate = day,
                        Note = note,
                        CreatedBy = userId, CreatedAt = now,
                        EditedBy = userId, EditedAt = now
                    }
                });
                return ClassTeacherResult.Ok(outcome);
            });
        }

        public async Task<ClassTeacherResult> RemoveAsync(int classId, int? sectionId, string note, DateTime today, string userId)
        {
            note = Clean(note);
            if (note?.Length > NoteMaxLength)
                return ClassTeacherResult.Fail("Keep the note under 500 characters.");
            var invalid = await ValidateTargetAsync(classId, sectionId);
            if (invalid != null) return invalid;

            return await RunAsync(async () =>
            {
                var current = (await _repository.GetCurrentOfClassForUpdateAsync(classId))
                    .SingleOrDefault(a => a.AcademicSectionId == sectionId);
                if (current == null)
                    return ClassTeacherResult.Fail("There is no class teacher to remove.");

                Close(current, ClassTeacherEndReasons.Removed, today.Date, userId);
                if (note != null)
                    current.Note = string.IsNullOrEmpty(current.Note) ? note : $"{current.Note} | {note}";
                await _repository.SaveChangesAsync(Array.Empty<ClassTeacherAssignment>());
                return ClassTeacherResult.Ok(OutcomeRemoved);
            });
        }

        /// <summary>A whole-class teacher and section teachers must never be current together.</summary>
        internal static ClassTeacherResult Conflict(IEnumerable<ClassTeacherAssignment> currentOfClass, int? sectionId)
        {
            if (sectionId == null && currentOfClass.Any(a => a.AcademicSectionId != null))
                return ClassTeacherResult.Fail("This class has section teachers. Remove them first to assign one teacher for the whole class.");
            if (sectionId != null && currentOfClass.Any(a => a.AcademicSectionId == null))
                return ClassTeacherResult.Fail("This class has a teacher for the whole class. Remove that teacher first to assign section teachers.");
            return null;
        }

        private async Task<ClassTeacherResult> ValidateTargetAsync(int classId, int? sectionId)
        {
            if (classId <= 0 || !await _repository.ClassExistsAsync(classId))
                return ClassTeacherResult.Fail("The selected class does not exist.");
            if (sectionId.HasValue && !await _repository.SectionBelongsToClassAsync(sectionId.Value, classId))
                return ClassTeacherResult.Fail("The selected section does not belong to this class.");
            return null;
        }

        private static void Close(ClassTeacherAssignment current, string reason, DateTime day, string userId)
        {
            // A period that started today and ends today still shows as that one day.
            current.EndDate = day < current.StartDate ? current.StartDate : day;
            current.EndReason = reason;
            current.EndedBy = userId;
            current.EditedBy = userId;
            current.EditedAt = DateTime.Now;
        }

        private async Task<ClassTeacherResult> RunAsync(Func<Task<ClassTeacherResult>> work)
        {
            try
            {
                return await _repository.ExecuteInTransactionAsync(work, r => r.Succeeded);
            }
            catch (DbUpdateException)
            {
                // The unique "one current teacher" indexes: someone else saved this class meanwhile.
                return ClassTeacherResult.Fail("Someone else changed this class teacher just now. Reload the page and try again.");
            }
        }

        private static string Clean(string note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
