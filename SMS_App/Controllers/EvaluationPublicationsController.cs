using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using SMS_App.Utilities.Institutes;

namespace SMS_App.Controllers;

/// <summary>Admin > Evaluation > Publications: build immutable ranked snapshots and publish them.</summary>
[Authorize(Policy = "PublishEvaluationResultsPolicy")]
public class EvaluationPublicationsController : Controller
{
    private readonly IEvaluationPublicationManager _publications;
    private readonly IEvaluationPeriodManager _periods;
    private readonly IAcademicSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _users;

    public EvaluationPublicationsController(IEvaluationPublicationManager publications, IEvaluationPeriodManager periods,
        IAcademicSessionManager sessions, UserManager<ApplicationUser> users)
    {
        _publications = publications; _periods = periods; _sessions = sessions; _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _publications.GetPublicationsAsync(publishedOnly: false));

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var pub = await _publications.GetWithItemsAsync(id);
        if (pub == null) return NotFound();
        return View(pub);
    }

    [HttpGet]
    public async Task<IActionResult> CreateMonthly()
    {
        // Only approved/published periods can be published.
        var periods = await _periods.GetPeriodsAsync(null, null, null);
        ViewBag.Periods = periods.Where(p => p.Status == (int)EvaluationPeriodStatus.Approved || p.Status == (int)EvaluationPeriodStatus.Published).ToList();
        return View(new EvaluationPublicationRequest { ScoreType = (int)EvaluationPublicationScoreType.VotingScore, Audience = (int)EvaluationPublicationAudience.Public, ShowScores = true, PublishNow = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMonthly(EvaluationPublicationRequest request)
    {
        var r = await _publications.CreateFromMonthlyAsync(request, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        if (!r.Succeeded)
        {
            var periods = await _periods.GetPeriodsAsync(null, null, null);
            ViewBag.Periods = periods.Where(p => p.Status == (int)EvaluationPeriodStatus.Approved || p.Status == (int)EvaluationPeriodStatus.Published).ToList();
            return View(request);
        }
        return RedirectToAction(nameof(Details), new { id = r.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> CreateYearly()
    {
        ViewBag.Sessions = (await _sessions.GetAllAsync()).Where(s => s.Status).ToList();
        return View(new EvaluationPublicationRequest { ScoreType = (int)EvaluationPublicationScoreType.VotingScore, Audience = (int)EvaluationPublicationAudience.Public, ShowScores = true, PublishNow = true, Year = InstituteClock.Now().Year });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateYearly(EvaluationPublicationRequest request)
    {
        var r = await _publications.CreateFromYearlyAsync(request, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        if (!r.Succeeded)
        {
            ViewBag.Sessions = (await _sessions.GetAllAsync()).Where(s => s.Status).ToList();
            return View(request);
        }
        return RedirectToAction(nameof(Details), new { id = r.EntityId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id)
    {
        var r = await _publications.PublishAsync(id, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unpublish(int id)
    {
        var r = await _publications.UnpublishAsync(id, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
