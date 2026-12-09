using System.Collections.Generic;

namespace SMS_App.Areas.API.Models;

// Mobile JSON contract for PUBLISHED evaluation results. These expose only approved, published,
// public-audience snapshots and their frozen ranked items — never a ballot, a voter, or an
// unpublished/limited-audience result. Serialized camelCase.

public class EvaluationPublicationSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public int Year { get; set; }
    public int? Month { get; set; }
    /// <summary>"voting" or "combined".</summary>
    public string ScoreType { get; set; }
    public bool ShowScores { get; set; }
}

public class EvaluationPublicationDetailDto : EvaluationPublicationSummaryDto
{
    public List<EvaluationPublicationItemDto> Items { get; set; } = new();
}

public class EvaluationPublicationItemDto
{
    public int Rank { get; set; }
    /// <summary>"teacher" or "employee".</summary>
    public string TargetType { get; set; }
    public string Name { get; set; }
    public string Designation { get; set; }
    public string PhotoUrl { get; set; }
    /// <summary>Null when the publication hides scores.</summary>
    public decimal? Score { get; set; }
}
