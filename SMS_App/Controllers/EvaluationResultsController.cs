using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS_App.Utilities.Institutes;

namespace SMS_App.Controllers;

/// <summary>
/// Admin > Evaluation > Results: calculate, approve, record management assessments and view monthly
/// / yearly results. Only aggregate results are shown — never an individual ballot or voter.
/// </summary>
[Authorize(Policy = "ViewEvaluationAnalyticsPolicy")]
public class EvaluationResultsController : Controller
{
    private readonly IEvaluationResultManager _results;
    private readonly IEvaluationPeriodManager _periods;
    private readonly IAcademicSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _users;

    public EvaluationResultsController(IEvaluationResultManager results, IEvaluationPeriodManager periods,
        IAcademicSessionManager sessions, UserManager<ApplicationUser> users)
    {
        _results = results; _periods = periods; _sessions = sessions; _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year)
    {
        var periods = await _periods.GetPeriodsAsync(null, year, null);
        ViewBag.Year = year;
        return View(periods);
    }

    [HttpGet]
    public async Task<IActionResult> Monthly(int id)
    {
        var period = await _periods.GetWithCriteriaAsync(id);
        if (period == null) return NotFound();
        ViewBag.Period = period;
        var results = await _results.GetMonthlyResultsAsync(id);
        return View(results);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CalculateEvaluationResultsPolicy")]
    public async Task<IActionResult> Calculate(int id)
    {
        var r = await _results.CalculateAsync(id, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Monthly), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ApproveEvaluationResultsPolicy")]
    public async Task<IActionResult> Approve(int id)
    {
        var r = await _results.ApproveAsync(id, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Monthly), new { id });
    }

    [HttpGet]
    [Authorize(Policy = "CalculateEvaluationResultsPolicy")]
    public async Task<IActionResult> Assessments(int id)
    {
        var period = await _periods.GetWithCriteriaAsync(id);
        if (period == null) return NotFound();
        ViewBag.Period = period;
        ViewBag.Targets = await _periods.GetTargetsAsync(id);
        ViewBag.Existing = (await _results.GetAuthorityAssessmentsAsync(id)).ToDictionary(a => a.EvaluationTargetId, a => a);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CalculateEvaluationResultsPolicy")]
    public async Task<IActionResult> SaveAssessment(int periodId, int targetId, decimal score, decimal maxScore, string note)
    {
        var r = await _results.SaveAuthorityAssessmentAsync(periodId, targetId, score, maxScore <= 0 ? 10m : maxScore, note, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Assessments), new { id = periodId });
    }

    [HttpGet]
    public async Task<IActionResult> Yearly(int? sessionId, int? year)
    {
        ViewBag.Sessions = (await _sessions.GetAllAsync()).Where(s => s.Status).ToList();
        ViewBag.SessionId = sessionId; ViewBag.Year = year;
        if (sessionId.HasValue && year.HasValue)
            ViewBag.Results = await _results.GetYearlyResultsAsync(sessionId.Value, year.Value);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CalculateEvaluationResultsPolicy")]
    public async Task<IActionResult> AggregateYear(int sessionId, int year, int scoreType, int aggregationPolicy, int tieBreakPolicy)
    {
        var r = await _results.AggregateYearAsync(sessionId, year, scoreType, aggregationPolicy, tieBreakPolicy, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Yearly), new { sessionId, year });
    }
}
