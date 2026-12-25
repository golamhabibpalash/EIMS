using System.Collections.Generic;

namespace SMS.BLL.Managers.StudentPromotion
{
    /// <summary>What to do with one student on the Promotion screen.</summary>
    public enum StudentPromotionAction
    {
        /// <summary>Move to the target class in the new session.</summary>
        Promote = 1,
        /// <summary>Keep in the same class in the new session.</summary>
        Repeat = 2,
        /// <summary>Left the institute: deactivate.</summary>
        Leave = 3,
        /// <summary>No change now (e.g. result pending).</summary>
        Skip = 4,
    }

    /// <param name="Roll">The 3-digit roll (1–999) in the new class; ignored for Leave and Skip.</param>
    public sealed record StudentPromotionItem(int StudentId, StudentPromotionAction Action, int Roll);

    public sealed class StudentPromotionRequest
    {
        public int FromSessionId { get; set; }
        public int FromClassId { get; set; }
        public int? FromSectionId { get; set; }
        public int ToSessionId { get; set; }
        public int ToClassId { get; set; }
        public int? ToSectionId { get; set; }
        public List<StudentPromotionItem> Items { get; set; } = new();
    }

    /// <summary>An English message template ({0}, {1}… placeholders) for the localizer, optionally about one student.</summary>
    public sealed record StudentPromotionError(int? StudentId, string Message, params object[] Args);

    public sealed class StudentPromotionResult
    {
        public List<StudentPromotionError> Errors { get; } = new();
        public int Promoted { get; set; }
        public int Repeated { get; set; }
        public int Left { get; set; }
        public bool Succeeded => Errors.Count == 0;
    }
}
