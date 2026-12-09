using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities.Enums;
using SMS_App.ViewModels.Evaluation;

namespace SMS_App.Controllers;

/// <summary>
/// Admin > Evaluation dashboard: a read-only overview of periods and their status. Individual
/// ballots and voter identities are never shown here (the managers expose no such data).
/// </summary>
[Authorize]
public class EvaluationController : Controller
{
    private readonly IEvaluationPeriodManager _periods;

    public EvaluationController(IEvaluationPeriodManager periods) => _periods = periods;

    [HttpGet]
    [Authorize(Policy = "ViewEvaluationPolicy")]
    public async Task<IActionResult> Index()
    {
        var periods = await _periods.GetPeriodsAsync(null, null, null);
        var vm = new EvaluationDashboardVM
        {
            TotalPeriods = periods.Count,
            OpenPeriods = periods.Count(p => p.Status == (int)EvaluationPeriodStatus.Open),
            AwaitingApproval = periods.Count(p => p.Status == (int)EvaluationPeriodStatus.Calculated),
            Published = periods.Count(p => p.Status == (int)EvaluationPeriodStatus.Published),
            Recent = periods.Take(10).ToList()
        };
        return View(vm);
    }
}
