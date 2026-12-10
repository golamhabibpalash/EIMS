namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// One frozen ranked entry inside a publication. Holds only the public-safe, snapshotted display
    /// fields — never a voter reference, never criterion-level detail unless intentionally published.
    /// Score is null when the parent publication hides scores.
    /// </summary>
    public class EvaluationPublicationItem
    {
        public int Id { get; set; }

        public int EvaluationPublicationId { get; set; }
        public EvaluationPublication EvaluationPublication { get; set; }

        public int Rank { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationTargetType"/>.</summary>
        public int TargetType { get; set; }

        /// <summary>Employee id is kept for internal joins only; never exposed by public endpoints.</summary>
        public int EmployeeId { get; set; }

        public string DisplayName { get; set; }
        public string DesignationSnapshot { get; set; }
        public string PhotoSnapshot { get; set; }

        /// <summary>Null when the publication is configured to hide scores.</summary>
        public decimal? Score { get; set; }

        public int? ValidBallotCount { get; set; }
    }
}
