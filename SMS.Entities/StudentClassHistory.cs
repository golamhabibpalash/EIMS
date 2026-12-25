using SMS.Entities.Enums;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities
{
    /// <summary>
    /// The class, section and roll a student had in one session, written when the student is
    /// promoted, kept in the same class or leaves (Students › Promotion), with where they went.
    /// One row per student and session; rows are never edited.
    /// </summary>
    public class StudentClassHistory : CommonProps
    {
        public int StudentId { get; set; }

        // Where the student was in that session.
        public int AcademicSessionId { get; set; }
        public int AcademicClassId { get; set; }
        public int? AcademicSectionId { get; set; }
        public int ClassRoll { get; set; }

        public StudentPromotionOutcome Outcome { get; set; }

        // Where the student went (empty when they left).
        public int? ToAcademicSessionId { get; set; }
        public int? ToAcademicClassId { get; set; }
        public int? ToAcademicSectionId { get; set; }
        public int? ToClassRoll { get; set; }

        [StringLength(200)]
        public string Note { get; set; }
    }
}
