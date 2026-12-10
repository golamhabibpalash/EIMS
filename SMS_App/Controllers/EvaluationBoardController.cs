using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS_App.Utilities.Institutes;

namespace SMS_App.Controllers;

/// <summary>
/// Public evaluation results board. Anonymous visitors see Public publications; signed-in users also
/// see Authenticated ones, and staff see Internal ones. Only published snapshots past their go-live
/// time are ever returned, and only the frozen published items — never a ballot, voter or unpublished
/// result.
/// </summary>
[AllowAnonymous]
[Route("results")]
public class EvaluationBoardController : Controller
{
    private readonly IEvaluationPublicationManager _publications;

    public EvaluationBoardController(IEvaluationPublicationManager publications) => _publications = publications;

    private int MaxAudience()
    {
        if (!(User?.Identity?.IsAuthenticated ?? false)) return (int)EvaluationPublicationAudience.Public;
        bool staff = User.IsInRole("SuperAdmin") || User.IsInRole("Admin") || User.IsInRole("Teacher");
        return staff ? (int)EvaluationPublicationAudience.Internal : (int)EvaluationPublicationAudience.Authenticated;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var list = await _publications.GetVisibleAsync(MaxAudience(), InstituteClock.Now());
        return View(list);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var pub = await _publications.GetWithItemsAsync(id);
        var now = InstituteClock.Now();
        if (pub == null || !pub.IsPublished || pub.Audience > MaxAudience() || (pub.PublishAt.HasValue && pub.PublishAt.Value > now))
            return NotFound();
        return View(pub);
    }
}
