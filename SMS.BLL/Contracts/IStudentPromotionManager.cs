using SMS.BLL.Managers.StudentPromotion;
using SMS.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>Students › Promotion: move a class to the next session and keep each student's class history.</summary>
    public interface IStudentPromotionManager
    {
        /// <summary>Active students of a session and class (and section), by roll.</summary>
        Task<List<Student>> GetClassStudentsAsync(int sessionId, int classId, int? sectionId);

        /// <summary>Students of the list already recorded (promoted, kept or left) for the session.</summary>
        Task<HashSet<int>> GetStudentsWithHistoryAsync(ICollection<int> studentIds, int sessionId);

        /// <summary>
        /// Promotes, keeps in class or marks as left, all in one transaction: nothing is saved when any
        /// student fails a rule. Writes one history row per student for the source session.
        /// </summary>
        Task<StudentPromotionResult> PromoteAsync(StudentPromotionRequest request, string user);

        /// <summary>A student's class history, newest first.</summary>
        Task<List<StudentClassHistory>> GetHistoryAsync(int studentId);
    }
}
