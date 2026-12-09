using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SMS.BLL.Contracts;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Enums;
using SMS.Entities.Evaluation;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.Evaluation;

namespace SMS_App.Controllers;

/// <summary>Admin > Evaluation > Periods: create/edit monthly cycles and drive their lifecycle.</summary>
[Authorize(Policy = "ManageEvaluationPeriodsPolicy")]
public class EvaluationPeriodsController : Controller
{
    public const string TeacherRole = "Teacher";

    private readonly IEvaluationPeriodManager _periods;
    private readonly IEvaluationTemplateManager _templates;
    private readonly IAcademicSessionManager _sessions;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IStringLocalizer<SharedResource> _l;

    public EvaluationPeriodsController(IEvaluationPeriodManager periods, IEvaluationTemplateManager templates,
        IAcademicSessionManager sessions, UserManager<ApplicationUser> users, IStringLocalizer<SharedResource> l)
    {
        _periods = periods; _templates = templates; _sessions = sessions; _users = users; _l = l;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? status)
    {
        var list = await _periods.GetPeriodsAsync(null, year, status);
        ViewBag.Year = year; ViewBag.Status = status;
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var now = InstituteClock.Now();
        await PopulateListsAsync();
        var vm = new PeriodFormVM
        {
            Year = now.Year, Month = now.Month,
            StartDate = new System.DateTime(now.Year, now.Month, 1),
            EndDate = new System.DateTime(now.Year, now.Month, 1).AddMonths(1).AddDays(-1),
            VotingOpensAt = now, VotingClosesAt = now.AddDays(7),
            Title = $"{now:MMMM} {now.Year} Evaluation"
        };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PeriodFormVM vm)
    {
        if (!ModelState.IsValid) { await PopulateListsAsync(); return View(vm); }
        var model = await ToModelAsync(vm);
        if (model == null) { TempData["error"] = _l["Choose a template that has a current version with criteria."].Value; await PopulateListsAsync(); return View(vm); }

        var r = await _periods.CreateAsync(model, await TeacherIdsAsync(), _users.GetUserId(User), InstituteClock.Now());
        if (!r.Succeeded) { TempData["error"] = r.Message; await PopulateListsAsync(); return View(vm); }
        TempData["success"] = r.Message;
        return RedirectToAction(nameof(Details), new { id = r.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await _periods.GetWithCriteriaAsync(id);
        if (p == null) return NotFound();
        if (!EvaluationPeriodRulesEditable(p.Status)) { TempData["error"] = _l["Only draft or scheduled periods can be edited."].Value; return RedirectToAction(nameof(Details), new { id }); }
        await PopulateListsAsync();
        return View(FromPeriod(p));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PeriodFormVM vm)
    {
        if (!ModelState.IsValid) { await PopulateListsAsync(); return View(vm); }
        var model = await ToModelAsync(vm);
        if (model == null) { TempData["error"] = _l["Choose a template that has a current version with criteria."].Value; await PopulateListsAsync(); return View(vm); }

        var r = await _periods.UpdateConfigAsync(model, await TeacherIdsAsync(), _users.GetUserId(User), InstituteClock.Now());
        if (!r.Succeeded) { TempData["error"] = r.Message; await PopulateListsAsync(); return View(vm); }
        TempData["success"] = r.Message;
        return RedirectToAction(nameof(Details), new { id = vm.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var p = await _periods.GetWithCriteriaAsync(id);
        if (p == null) return NotFound();
        ViewBag.Targets = await _periods.GetTargetsAsync(id);
        ViewBag.Voters = await _periods.GetEligibleVotersAsync(id);
        return View(p);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transition(int id, int toStatus)
    {
        var r = await _periods.TransitionAsync(id, toStatus, await TeacherIdsAsync(), _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---- helpers -------------------------------------------------------------

    private static bool EvaluationPeriodRulesEditable(int status) =>
        status == (int)EvaluationPeriodStatus.Draft || status == (int)EvaluationPeriodStatus.Scheduled;

    private async Task PopulateListsAsync()
    {
        var sessions = (await _sessions.GetAllAsync()).Where(s => s.Status)
            .Select(s => new SelectListItem($"{s.Name}{(s.CurrentSession ? " (current)" : "")}", s.Id.ToString())).ToList();
        ViewBag.Sessions = sessions;
        var templates = await _templates.GetTemplatesAsync(includeInactive: false);
        ViewBag.Templates = templates.Select(t => new SelectListItem(t.Name, t.Id.ToString())).ToList();
    }

    private async Task<EvaluationPeriodEditModel> ToModelAsync(PeriodFormVM vm)
    {
        var current = await _templates.GetCurrentVersionAsync(vm.EvaluationTemplateId);
        if (current == null || current.Criteria == null || !current.Criteria.Any()) return null;

        var m = new EvaluationPeriodEditModel
        {
            Id = vm.Id, AcademicSessionId = vm.AcademicSessionId, Year = vm.Year, Month = vm.Month,
            Title = vm.Title, Description = vm.Description,
            StartDate = vm.StartDate, EndDate = vm.EndDate, VotingOpensAt = vm.VotingOpensAt, VotingClosesAt = vm.VotingClosesAt,
            EvaluationTemplateId = vm.EvaluationTemplateId, EvaluationTemplateVersionId = current.Id,
            ScoringPolicy = vm.ScoringPolicy, MinParticipationThreshold = vm.MinParticipationThreshold,
            EligibleStudentVoters = vm.EligibleStudentVoters, EligibleTeacherVoters = vm.EligibleTeacherVoters,
            EligibleEmployeeVoters = vm.EligibleEmployeeVoters, IncludeTeacherTargets = vm.IncludeTeacherTargets,
            IncludeEmployeeTargets = vm.IncludeEmployeeTargets, AttendanceIntegrationEnabled = vm.AttendanceIntegrationEnabled,
            CombinedScoringEnabled = vm.CombinedScoringEnabled, VotingWeightPercent = vm.VotingWeightPercent,
            AttendanceWeightPercent = vm.AttendanceWeightPercent, ManagementWeightPercent = vm.ManagementWeightPercent,
            YearlyAggregationPolicy = vm.YearlyAggregationPolicy, TieBreakPolicy = vm.TieBreakPolicy
        };
        m.GroupWeights[(int)EvaluationVoterType.Student] = vm.StudentGroupWeight;
        m.GroupWeights[(int)EvaluationVoterType.Teacher] = vm.TeacherGroupWeight;
        m.GroupWeights[(int)EvaluationVoterType.Employee] = vm.EmployeeGroupWeight;
        return m;
    }

    private static PeriodFormVM FromPeriod(EvaluationPeriod p)
    {
        var gw = (p.GroupWeights ?? new List<EvaluationGroupWeight>()).ToDictionary(g => g.VoterType, g => g.WeightPercent);
        return new PeriodFormVM
        {
            Id = p.Id, AcademicSessionId = p.AcademicSessionId, Year = p.Year, Month = p.Month,
            Title = p.Title, Description = p.Description, StartDate = p.StartDate, EndDate = p.EndDate,
            VotingOpensAt = p.VotingOpensAt, VotingClosesAt = p.VotingClosesAt,
            EvaluationTemplateId = p.EvaluationTemplateId, EvaluationTemplateVersionId = p.EvaluationTemplateVersionId,
            ScoringPolicy = p.ScoringPolicy, MinParticipationThreshold = p.MinParticipationThreshold,
            EligibleStudentVoters = p.EligibleStudentVoters, EligibleTeacherVoters = p.EligibleTeacherVoters,
            EligibleEmployeeVoters = p.EligibleEmployeeVoters, IncludeTeacherTargets = p.IncludeTeacherTargets,
            IncludeEmployeeTargets = p.IncludeEmployeeTargets, AttendanceIntegrationEnabled = p.AttendanceIntegrationEnabled,
            CombinedScoringEnabled = p.CombinedScoringEnabled, VotingWeightPercent = p.VotingWeightPercent,
            AttendanceWeightPercent = p.AttendanceWeightPercent, ManagementWeightPercent = p.ManagementWeightPercent,
            YearlyAggregationPolicy = p.YearlyAggregationPolicy, TieBreakPolicy = p.TieBreakPolicy,
            StudentGroupWeight = gw.TryGetValue((int)EvaluationVoterType.Student, out var s) ? s : 0,
            TeacherGroupWeight = gw.TryGetValue((int)EvaluationVoterType.Teacher, out var t) ? t : 0,
            EmployeeGroupWeight = gw.TryGetValue((int)EvaluationVoterType.Employee, out var e) ? e : 0
        };
    }

    private async Task<System.Collections.Generic.HashSet<int>> TeacherIdsAsync() =>
        (await _users.GetUsersInRoleAsync(TeacherRole)).Where(u => u.UserType == 'e' && u.ReferenceId > 0).Select(u => u.ReferenceId).ToHashSet();
}
