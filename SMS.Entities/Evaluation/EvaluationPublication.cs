using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// An immutable published snapshot of a ranking (monthly or yearly). Its items are frozen at
    /// publish time (<see cref="EvaluationPublicationItem"/>) so later votes, recalculations or
    /// configuration changes never alter what was published. Re-publishing a correction creates a
    /// new version rather than mutating this one. Public endpoints only ever read rows where
    /// IsPublished is true.
    /// </summary>
    public class EvaluationPublication : CommonProps
    {
        [Required, StringLength(200)]
        public string Title { get; set; }

        [StringLength(2000)]
        public string Description { get; set; }

        public int AcademicSessionId { get; set; }
        public AcademicSession AcademicSession { get; set; }

        public int Year { get; set; }

        /// <summary>Null for a yearly publication; 1..12 for a monthly one.</summary>
        public int? Month { get; set; }

        /// <summary>Source monthly period, when this publishes a single month.</summary>
        public int? EvaluationPeriodId { get; set; }

        /// <summary>Null = all target types; else <see cref="SMS.Entities.Enums.EvaluationTargetType"/>.</summary>
        public int? TargetType { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationPublicationScoreType"/>.</summary>
        public int ScoreType { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationPublicationAudience"/>.</summary>
        public int Audience { get; set; }

        /// <summary>When false, only ranks/names are shown — numeric scores are withheld.</summary>
        public bool ShowScores { get; set; }

        /// <summary>Top-N to show; null = all qualifying targets.</summary>
        public int? TopN { get; set; }

        public bool IsPublished { get; set; }

        /// <summary>Scheduled go-live; publication is only publicly visible once PublishedAt has passed.</summary>
        public DateTime? PublishAt { get; set; }

        public DateTime? PublishedAt { get; set; }
        [StringLength(450)]
        public string PublishedBy { get; set; }

        public DateTime? UnpublishedAt { get; set; }

        public int Version { get; set; } = 1;

        /// <summary>Links a corrected re-publication back to the original it supersedes.</summary>
        public int? SupersedesPublicationId { get; set; }

        public DateTime SnapshotAt { get; set; }

        public ICollection<EvaluationPublicationItem> Items { get; set; }
    }
}
