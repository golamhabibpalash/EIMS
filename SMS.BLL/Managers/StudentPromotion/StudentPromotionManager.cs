using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.StudentPromotion
{
    public class StudentPromotionManager : IStudentPromotionManager
    {
        private readonly IStudentPromotionRepository _repository;

        public StudentPromotionManager(IStudentPromotionRepository repository)
        {
            _repository = repository;
        }

        public Task<List<Student>> GetClassStudentsAsync(int sessionId, int classId, int? sectionId) =>
            _repository.GetClassStudentsAsync(sessionId, classId, sectionId);

        public Task<HashSet<int>> GetStudentsWithHistoryAsync(ICollection<int> studentIds, int sessionId) =>
            _repository.GetStudentsWithHistoryAsync(studentIds, sessionId);

        public Task<List<StudentClassHistory>> GetHistoryAsync(int studentId) => _repository.GetHistoryAsync(studentId);

        public async Task<StudentPromotionResult> PromoteAsync(StudentPromotionRequest request, string user)
        {
            var result = new StudentPromotionResult();
            if (request == null)
            {
                result.Errors.Add(new StudentPromotionError(null, "Choose the session and class to promote from."));
                return result;
            }

            var fromSession = await _repository.GetSessionAsync(request.FromSessionId);
            var toSession = await _repository.GetSessionAsync(request.ToSessionId);
            var fromClass = await _repository.GetClassAsync(request.FromClassId);
            var toClass = request.ToClassId > 0 ? await _repository.GetClassAsync(request.ToClassId) : null;
            var toSection = request.ToSectionId > 0 ? await _repository.GetSectionAsync(request.ToSectionId.Value) : null;
            if (request.ToSectionId > 0 && toSection == null)
            {
                result.Errors.Add(new StudentPromotionError(null, "The chosen section no longer exists."));
                return result;
            }

            // Check and save in one serializable transaction, so two people promoting at once
            // cannot hand out the same roll.
            return await _repository.ExecuteInTransactionAsync(async () =>
            {
                var outcome = new StudentPromotionResult();
                var classStudents = await _repository.GetClassStudentsAsync(request.FromSessionId, request.FromClassId, request.FromSectionId);
                var ids = classStudents.Select(s => s.Id).ToList();
                var withHistory = fromSession == null ? new HashSet<int>() : await _repository.GetStudentsWithHistoryAsync(ids, fromSession.Id);
                var rolls = StudentPromotionRules.RequestedClassRolls(request, toSession, fromClass, toClass);
                var owners = rolls.Count == 0 ? new Dictionary<int, int>() : await _repository.GetRollOwnersAsync(rolls);

                var (plan, errors) = StudentPromotionRules.Plan(request, fromSession, toSession, fromClass, toClass, toSection,
                    classStudents, owners, withHistory);
                if (errors.Count > 0)
                {
                    outcome.Errors.AddRange(errors);
                    return outcome;
                }

                var now = DateTime.Now;
                var tracked = (await _repository.GetStudentsForUpdateAsync(plan.Select(p => p.Student.Id).ToList())).ToDictionary(s => s.Id);
                var history = new List<StudentClassHistory>();
                foreach (var move in plan)
                {
                    var student = tracked[move.Student.Id];
                    var row = new StudentClassHistory
                    {
                        StudentId = student.Id,
                        AcademicSessionId = student.AcademicSessionId,
                        AcademicClassId = student.AcademicClassId,
                        AcademicSectionId = student.AcademicSectionId,
                        ClassRoll = student.ClassRoll,
                        CreatedAt = now,
                        CreatedBy = user,
                        EditedAt = now,
                        EditedBy = user,
                        MACAddress = ""
                    };

                    if (move.Action == StudentPromotionAction.Leave)
                    {
                        row.Outcome = StudentPromotionOutcome.Left;
                        student.Status = false;
                        _repository.AddActivation(new StudentActivateHist
                        {
                            StudentId = student.Id,
                            IsActive = false,
                            ActionDateTime = now,
                            LastAction = "Leave",
                            CreatedAt = now,
                            CreatedBy = user,
                            EditedAt = now,
                            EditedBy = user,
                            MACAddress = ""
                        });
                        outcome.Left++;
                    }
                    else
                    {
                        row.Outcome = move.Action == StudentPromotionAction.Promote ? StudentPromotionOutcome.Promoted : StudentPromotionOutcome.Repeated;
                        row.ToAcademicSessionId = toSession.Id;
                        row.ToAcademicClassId = move.NewClassId;
                        row.ToAcademicSectionId = move.NewSectionId;
                        row.ToClassRoll = move.NewClassRoll;

                        student.AcademicSessionId = toSession.Id;
                        student.AcademicClassId = move.NewClassId.Value;
                        student.AcademicSectionId = move.NewSectionId;
                        student.ClassRoll = move.NewClassRoll.Value;
                        if (move.Action == StudentPromotionAction.Promote) outcome.Promoted++; else outcome.Repeated++;
                    }

                    student.EditedAt = now;
                    student.EditedBy = user;
                    history.Add(row);
                }

                _repository.AddHistory(history);
                await _repository.SaveAsync();
                return outcome;
            }, r => r.Succeeded);
        }
    }
}
