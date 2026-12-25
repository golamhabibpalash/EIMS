using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.StudentPromotion;
using SMS_App.ViewModels.StudentPromotions;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Students › Records › Promotion: moves a class into the new session, each student promoted to the
/// next class, kept in the same class, marked as left (deactivated) or left for later. Every student
/// gets a new class roll (session year + class + their three-digit roll, editable) and a history row.
/// Rules: <see cref="StudentPromotionRules"/>; one transaction per save (nothing saved on any error).
/// </summary>
[Authorize(Policy = "ViewStudentPromotionsPolicy")]
public class StudentPromotionsController : Controller
{
    private readonly IStudentPromotionManager _promotions;
    private readonly IAcademicSessionManager _sessions;
    private readonly IAcademicClassManager _classes;
    private readonly IAcademicSectionManager _sections;
    private readonly IAuthorizationService _authorization;
    private readonly IStringLocalizer<SharedResource> L;

    public StudentPromotionsController(IStudentPromotionManager promotions, IAcademicSessionManager sessions,
        IAcademicClassManager classes, IAcademicSectionManager sections, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer)
    {
        _promotions = promotions;
        _sessions = sessions;
        _classes = classes;
        _sections = sections;
        _authorization = authorization;
        L = localizer;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.Identity?.Name;

    [HttpGet]
    public async Task<IActionResult> Index(int? fromSessionId, int? fromClassId, int? fromSectionId,
        int? toSessionId, int? toClassId, int? toSectionId)
    {
        var vm = await BuildAsync(new StudentPromotionFormVM
        {
            FromSessionId = fromSessionId ?? 0,
            FromClassId = fromClassId ?? 0,
            FromSectionId = fromSectionId > 0 ? fromSectionId : null,
            ToSessionId = toSessionId ?? 0,
            ToClassId = toClassId ?? -1,
            ToSectionId = toSectionId > 0 ? toSectionId : null,
        }, posted: null);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "PromoteStudentsPolicy")]
    public async Task<IActionResult> Promote(StudentPromotionFormVM form)
    {
        form ??= new StudentPromotionFormVM();
        var request = new StudentPromotionRequest
        {
            FromSessionId = form.FromSessionId,
            FromClassId = form.FromClassId,
            FromSectionId = form.FromSectionId > 0 ? form.FromSectionId : null,
            ToSessionId = form.ToSessionId,
            ToClassId = form.ToClassId,
            ToSectionId = form.ToSectionId > 0 ? form.ToSectionId : null,
            Items = (form.Items ?? new()).Select(i => new StudentPromotionItem(i.StudentId, i.Action, i.Roll)).ToList()
        };

        var result = await _promotions.PromoteAsync(request, UserId);
        if (!result.Succeeded)
        {
            var vm = await BuildAsync(form, form.Items);
            foreach (var error in result.Errors)
            {
                var text = L[error.Message, error.Args ?? System.Array.Empty<object>()].Value;
                var row = error.StudentId == null ? null : vm.Rows.FirstOrDefault(r => r.StudentId == error.StudentId);
                if (row != null) row.Error = text; else vm.Errors.Add(text);
            }
            return View(nameof(Index), vm);
        }

        TempData["success"] = L["Saved: {0} promoted, {1} kept in the same class, {2} marked as left.", result.Promoted, result.Repeated, result.Left].Value;
        return RedirectToAction(nameof(Index), new
        {
            fromSessionId = form.FromSessionId,
            fromClassId = form.FromClassId,
            fromSectionId = form.FromSectionId,
            toSessionId = form.ToSessionId,
            toClassId = form.ToClassId,
            toSectionId = form.ToSectionId
        });
    }

    /// <summary>The page for a source/target choice; <paramref name="posted"/> keeps what the user typed after a failed save.</summary>
    private async Task<StudentPromotionVM> BuildAsync(StudentPromotionFormVM form, List<StudentPromotionItemVM> posted)
    {
        GlobalUI.PageTitle = "Student Promotion";
        var sessions = (await _sessions.GetAllAsync())
            .OrderByDescending(s => StudentPromotionRules.SessionYear(s.Name) ?? 0).ThenByDescending(s => s.Name).ToList();
        var classes = (await _classes.GetAllAsync()).OrderBy(c => c.ClassSerial).ThenBy(c => c.Name).ToList();
        var sections = (await _sections.GetAllAsync()).Where(s => s.Status).OrderBy(s => s.Name).ToList();

        var vm = new StudentPromotionVM
        {
            Sessions = sessions,
            Classes = classes,
            Sections = sections,
            FromClassId = form.FromClassId,
            FromSectionId = form.FromSectionId,
            ToSectionId = form.ToSectionId,
            CanPromote = (await _authorization.AuthorizeAsync(User, "PromoteStudentsPolicy")).Succeeded
        };

        // Sessions default to current → next (or previous → current once the new one is current).
        if (form.FromSessionId > 0 && form.ToSessionId > 0)
        {
            vm.FromSessionId = form.FromSessionId;
            vm.ToSessionId = form.ToSessionId;
        }
        else
        {
            var current = await _sessions.GetCurrentAcademicSessionAsync();
            var (from, to) = StudentPromotionDefaults.Sessions(sessions, current?.Id ?? 0);
            vm.FromSessionId = form.FromSessionId > 0 ? form.FromSessionId : from;
            vm.ToSessionId = form.ToSessionId > 0 ? form.ToSessionId : to;
        }
        // Target class defaults to the next class; 0 means "none chosen".
        vm.ToClassId = form.ToClassId >= 0 ? form.ToClassId : StudentPromotionDefaults.NextClass(classes, form.FromClassId);

        if (vm.FromSessionId <= 0 || vm.FromClassId <= 0) return vm;
        vm.Loaded = true;

        var students = await _promotions.GetClassStudentsAsync(vm.FromSessionId, vm.FromClassId, vm.FromSectionId);
        var done = students.Count == 0 ? new HashSet<int>()
            : await _promotions.GetStudentsWithHistoryAsync(students.Select(s => s.Id).ToList(), vm.FromSessionId);
        var sectionNames = sections.ToDictionary(s => s.Id, s => s.Name);
        var postedById = (posted ?? new()).GroupBy(p => p.StudentId).ToDictionary(g => g.Key, g => g.First());

        vm.Rows = students.Select(s =>
        {
            postedById.TryGetValue(s.Id, out var p);
            return new StudentPromotionRowVM
            {
                StudentId = s.Id,
                Name = s.Name,
                UniqueId = s.UniqueId,
                ClassRoll = s.ClassRoll,
                SectionName = s.AcademicSectionId is int sec && sectionNames.TryGetValue(sec, out var n) ? n : "",
                AlreadyDone = done.Contains(s.Id),
                Action = p?.Action ?? StudentPromotionAction.Promote,
                Roll = p?.Roll ?? StudentPromotionRules.RollPart(s.ClassRoll)
            };
        }).ToList();
        return vm;
    }
}
