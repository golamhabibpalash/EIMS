using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using SMS_App.Areas.API.Models;
using SMS_App.Utilities.Institutes;

namespace SMS_App.Areas.API.Controllers;

/// <summary>
/// Public published-results API for the SchoolBD app. Anonymous (like InstituteController) and
/// returns ONLY published, Public-audience snapshots past their go-live time — never ballots,
/// voters, or unpublished/limited results. The app reads these to show the results board.
/// </summary>
[Area("API")]
[Route("API/[controller]")]
[ApiController]
[AllowAnonymous]
public class EvaluationResultsController : ControllerBase
{
    private readonly IEvaluationPublicationManager _publications;

    public EvaluationResultsController(IEvaluationPublicationManager publications) => _publications = publications;

    /// <summary>GET /API/EvaluationResults/publications — published public publications.</summary>
    [HttpGet("publications")]
    public async Task<IActionResult> Publications()
    {
        var list = await _publications.GetVisibleAsync((int)EvaluationPublicationAudience.Public, InstituteClock.Now());
        return Ok(list.Select(ToSummary).ToList());
    }

    /// <summary>GET /API/EvaluationResults/publications/{id} — one published public publication with its items.</summary>
    [HttpGet("publications/{id:int}")]
    public async Task<IActionResult> Publication(int id)
    {
        var pub = await _publications.GetWithItemsAsync(id);
        var now = InstituteClock.Now();
        if (pub == null || !pub.IsPublished || pub.Audience != (int)EvaluationPublicationAudience.Public || (pub.PublishAt.HasValue && pub.PublishAt.Value > now))
            return NotFound();

        var dto = new EvaluationPublicationDetailDto
        {
            Id = pub.Id, Title = pub.Title, Description = pub.Description, Year = pub.Year, Month = pub.Month,
            ScoreType = ScoreTypeName(pub.ScoreType), ShowScores = pub.ShowScores,
            Items = (pub.Items ?? new System.Collections.Generic.List<EvaluationPublicationItem>())
                .OrderBy(i => i.TargetType).ThenBy(i => i.Rank)
                .Select(i => new EvaluationPublicationItemDto
                {
                    Rank = i.Rank,
                    TargetType = i.TargetType == (int)EvaluationTargetType.Teacher ? "teacher" : "employee",
                    Name = i.DisplayName,
                    Designation = i.DesignationSnapshot,
                    PhotoUrl = string.IsNullOrWhiteSpace(i.PhotoSnapshot) ? null : "/Images/Employee/photo/" + i.PhotoSnapshot,
                    Score = pub.ShowScores ? i.Score : null
                }).ToList()
        };
        return Ok(dto);
    }

    private static EvaluationPublicationSummaryDto ToSummary(EvaluationPublication p) => new()
    {
        Id = p.Id, Title = p.Title, Description = p.Description, Year = p.Year, Month = p.Month,
        ScoreType = ScoreTypeName(p.ScoreType), ShowScores = p.ShowScores
    };

    private static string ScoreTypeName(int v) =>
        v == (int)EvaluationPublicationScoreType.CombinedPerformanceScore ? "combined" : "voting";
}
