using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>Authority input describing a publication to build from approved results.</summary>
    public class EvaluationPublicationRequest
    {
        public string Title { get; set; }
        public string Description { get; set; }

        // Monthly source: a specific approved period. Yearly source: session + year.
        public int? EvaluationPeriodId { get; set; }
        public int AcademicSessionId { get; set; }
        public int Year { get; set; }
        public int? Month { get; set; }

        /// <summary>Null = all target types; else EvaluationTargetType.</summary>
        public int? TargetType { get; set; }

        /// <summary>EvaluationPublicationScoreType (voting vs combined).</summary>
        public int ScoreType { get; set; }

        /// <summary>EvaluationPublicationAudience.</summary>
        public int Audience { get; set; }

        public bool ShowScores { get; set; }

        /// <summary>Top-N to show; null = all qualifying.</summary>
        public int? TopN { get; set; }

        public bool PublishNow { get; set; }
        public DateTime? PublishAt { get; set; }
    }
}
