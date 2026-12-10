using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SMS.BLL.Contracts.Evaluation;
using SMS.Entities;
using SMS.Entities.Evaluation;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.Evaluation;

namespace SMS_App.Controllers;

/// <summary>Admin > Evaluation > Templates: create templates and cut immutable criteria versions.</summary>
[Authorize(Policy = "ManageEvaluationTemplatesPolicy")]
public class EvaluationTemplatesController : Controller
{
    private readonly IEvaluationTemplateManager _templates;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IStringLocalizer<SharedResource> _l;

    public EvaluationTemplatesController(IEvaluationTemplateManager templates, UserManager<ApplicationUser> users, IStringLocalizer<SharedResource> l)
    {
        _templates = templates; _users = users; _l = l;
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(await _templates.GetTemplatesAsync(includeInactive: true));

    [HttpGet]
    public IActionResult Create() => View(new TemplateCreateVM());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TemplateCreateVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var r = await _templates.CreateTemplateAsync(vm.Name, vm.Description, vm.TargetType, _users.GetUserId(User), InstituteClock.Now());
        if (!r.Succeeded) { TempData["error"] = r.Message; return View(vm); }
        TempData["success"] = r.Message;
        return RedirectToAction(nameof(Version), new { id = r.EntityId });
    }

    [HttpGet]
    public async Task<IActionResult> Version(int id)
    {
        var template = await _templates.GetTemplateWithCurrentVersionAsync(id);
        if (template == null) return NotFound();
        var current = template.Versions?.FirstOrDefault();
        var vm = new VersionEditVM
        {
            TemplateId = id,
            TemplateName = template.Name,
            WeightedScoring = current?.WeightedScoringEnabled ?? false,
            Criteria = (current?.Criteria ?? new List<EvaluationCriterion>())
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new CriterionRowVM
                {
                    Name = c.Name, Description = c.Description, MinScore = c.MinScore, MaxScore = c.MaxScore,
                    WeightPercent = c.WeightPercent, IsRequired = c.IsRequired,
                    AppliesToTeachers = c.AppliesToTeachers, AppliesToEmployees = c.AppliesToEmployees,
                    AppliesToStudentVoters = c.AppliesToStudentVoters, AppliesToTeacherVoters = c.AppliesToTeacherVoters,
                    AppliesToEmployeeVoters = c.AppliesToEmployeeVoters
                }).ToList()
        };
        if (vm.Criteria.Count == 0) vm.Criteria.Add(new CriterionRowVM());
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Version(VersionEditVM vm)
    {
        var rows = (vm.Criteria ?? new List<CriterionRowVM>())
            .Where(c => !string.IsNullOrWhiteSpace(c.Name))
            .Select((c, i) => new EvaluationCriterion
            {
                Name = c.Name, Description = c.Description, MinScore = c.MinScore, MaxScore = c.MaxScore,
                WeightPercent = c.WeightPercent, IsRequired = c.IsRequired, Status = true, DisplayOrder = i + 1,
                AppliesToTeachers = c.AppliesToTeachers, AppliesToEmployees = c.AppliesToEmployees,
                AppliesToStudentVoters = c.AppliesToStudentVoters, AppliesToTeacherVoters = c.AppliesToTeacherVoters,
                AppliesToEmployeeVoters = c.AppliesToEmployeeVoters
            }).ToList();

        var r = await _templates.SaveNewVersionAsync(vm.TemplateId, vm.WeightedScoring, vm.Notes, rows, _users.GetUserId(User), InstituteClock.Now());
        if (!r.Succeeded) { TempData["error"] = r.Message; return View(vm); }
        TempData["success"] = r.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, bool active)
    {
        var r = await _templates.SetTemplateStatusAsync(id, active, _users.GetUserId(User), InstituteClock.Now());
        TempData[r.Succeeded ? "success" : "error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
