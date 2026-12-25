using SMS.BLL.Managers.StudentPromotion;
using SMS.Entities;
using System.Collections.Generic;

namespace SMS_App.ViewModels.StudentPromotions
{
    /// <summary>Students › Records › Promotion.</summary>
    public class StudentPromotionVM
    {
        public List<AcademicSession> Sessions { get; set; } = new();
        public List<AcademicClass> Classes { get; set; } = new();
        public List<AcademicSection> Sections { get; set; } = new();

        public int FromSessionId { get; set; }
        public int FromClassId { get; set; }
        public int? FromSectionId { get; set; }
        public int ToSessionId { get; set; }
        public int ToClassId { get; set; }
        public int? ToSectionId { get; set; }

        /// <summary>True once a source session and class are chosen and the list is shown.</summary>
        public bool Loaded { get; set; }
        public bool CanPromote { get; set; }

        public List<StudentPromotionRowVM> Rows { get; set; } = new();

        /// <summary>Translated messages that are not about one student.</summary>
        public List<string> Errors { get; set; } = new();
    }

    public class StudentPromotionRowVM
    {
        public int StudentId { get; set; }
        public string Name { get; set; }
        public string UniqueId { get; set; }
        public int ClassRoll { get; set; }
        public string SectionName { get; set; }
        public StudentPromotionAction Action { get; set; } = StudentPromotionAction.Promote;
        public int Roll { get; set; }

        /// <summary>Already promoted, kept or marked as left for this session (from an earlier run).</summary>
        public bool AlreadyDone { get; set; }

        /// <summary>Translated message about this student, after a failed save.</summary>
        public string Error { get; set; }
    }

    /// <summary>The posted form.</summary>
    public class StudentPromotionFormVM
    {
        public int FromSessionId { get; set; }
        public int FromClassId { get; set; }
        public int? FromSectionId { get; set; }
        public int ToSessionId { get; set; }
        public int ToClassId { get; set; }
        public int? ToSectionId { get; set; }
        public List<StudentPromotionItemVM> Items { get; set; } = new();
    }

    public class StudentPromotionItemVM
    {
        public int StudentId { get; set; }
        public StudentPromotionAction Action { get; set; }
        public int Roll { get; set; }
    }

    /// <summary>Default "from" and "to" sessions, and the class after a class.</summary>
    public static class StudentPromotionDefaults
    {
        /// <summary>
        /// When a session after the current one exists, promote from the current one into it;
        /// otherwise (the new session is already current) from the one before into the current one.
        /// </summary>
        public static (int From, int To) Sessions(IReadOnlyList<AcademicSession> sessions, int currentSessionId)
        {
            var ordered = new List<(AcademicSession Session, int Year)>();
            foreach (var s in sessions)
            {
                var year = StudentPromotionRules.SessionYear(s.Name);
                if (year != null) ordered.Add((s, year.Value));
            }
            ordered.Sort((a, b) => a.Year.CompareTo(b.Year));
            var index = ordered.FindIndex(o => o.Session.Id == currentSessionId);
            if (index < 0) return (currentSessionId, 0);
            if (index + 1 < ordered.Count) return (ordered[index].Session.Id, ordered[index + 1].Session.Id);
            return index > 0 ? (ordered[index - 1].Session.Id, ordered[index].Session.Id) : (currentSessionId, 0);
        }

        /// <summary>The class with the next class serial, or 0 for the last class.</summary>
        public static int NextClass(IReadOnlyList<AcademicClass> classes, int classId)
        {
            AcademicClass current = null;
            foreach (var c in classes) if (c.Id == classId) current = c;
            if (current == null) return 0;
            AcademicClass next = null;
            foreach (var c in classes)
                if (c.Status && c.ClassSerial > current.ClassSerial && (next == null || c.ClassSerial < next.ClassSerial)) next = c;
            return next?.Id ?? 0;
        }
    }
}
