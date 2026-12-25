namespace SMS.Entities.Enums
{
    /// <summary>What happened to a student at the end of a session (Students › Promotion).</summary>
    public enum StudentPromotionOutcome
    {
        /// <summary>Moved to the target class in the new session.</summary>
        Promoted = 1,
        /// <summary>Kept in the same class in the new session.</summary>
        Repeated = 2,
        /// <summary>Left the institute (passed out, transferred); the student is deactivated.</summary>
        Left = 3,
    }
}
