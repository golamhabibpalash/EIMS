using System;

namespace SMS.Entities.Evaluation
{
    /// <summary>
    /// Yearly aggregate for a target across the monthly results of a calendar year within an
    /// academic session. Months with insufficient data are excluded per the configured policy and
    /// counted in MonthsExcluded — never silently treated as zero.
    /// </summary>
    public class EvaluationYearlyResult
    {
        public int Id { get; set; }

        public int AcademicSessionId { get; set; }
        public AcademicSession AcademicSession { get; set; }

        public int Year { get; set; }

        public int EmployeeId { get; set; }
        public Employee Employee { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationTargetType"/>.</summary>
        public int TargetType { get; set; }

        public string EmployeeNameSnapshot { get; set; }
        public string DesignationSnapshot { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationYearlyAggregationPolicy"/>.</summary>
        public int AggregationPolicy { get; set; }

        /// <summary><see cref="SMS.Entities.Enums.EvaluationPublicationScoreType"/> this aggregate is over.</summary>
        public int ScoreType { get; set; }

        public decimal FinalScore { get; set; }

        public int MonthsIncluded { get; set; }
        public int MonthsExcluded { get; set; }

        public int? Rank { get; set; }

        public DateTime CalculatedAt { get; set; }
    }
}
