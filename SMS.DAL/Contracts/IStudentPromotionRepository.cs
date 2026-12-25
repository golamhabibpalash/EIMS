using SMS.DAL.Contracts.Base;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>Students › Promotion: moving a class to the next session, and the class history it keeps.</summary>
    public interface IStudentPromotionRepository : IRepository<StudentClassHistory>
    {
        Task<AcademicSession> GetSessionAsync(int id);
        Task<AcademicClass> GetClassAsync(int id);
        Task<AcademicSection> GetSectionAsync(int id);

        /// <summary>Active students of a session and class (and section, when given), by roll.</summary>
        Task<List<Student>> GetClassStudentsAsync(int sessionId, int classId, int? sectionId);

        /// <summary>Students with the given ids, tracked so they can be updated.</summary>
        Task<List<Student>> GetStudentsForUpdateAsync(ICollection<int> studentIds);

        /// <summary>Which of these full class rolls already belong to a student: roll → student id.</summary>
        Task<Dictionary<int, int>> GetRollOwnersAsync(ICollection<int> classRolls);

        /// <summary>Students of the list that already have a history row for the session.</summary>
        Task<HashSet<int>> GetStudentsWithHistoryAsync(ICollection<int> studentIds, int sessionId);

        /// <summary>A student's class history, newest first.</summary>
        Task<List<StudentClassHistory>> GetHistoryAsync(int studentId);

        /// <summary>Adds rows without saving; the caller saves inside its transaction.</summary>
        void AddHistory(IEnumerable<StudentClassHistory> rows);
        void AddActivation(StudentActivateHist row);
        Task SaveAsync();

        /// <summary>Runs the work in one serializable transaction (inside the EF execution strategy); commits when <paramref name="commit"/> says so.</summary>
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit);
    }
}
