using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.ClassTeachers;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Admin > Academic > Class Teachers: assign, replace or remove the class teacher of a class or
/// section, switch their attendance management on/off, and see the full history.
/// Only logins in the "Teacher" role can be chosen as a class teacher.
/// </summary>
[Authorize]
public class ClassTeachersController : Controller
{
    public const string TeacherRole = "Teacher";

    private readonly IClassTeacherManager _classTeachers;
    private readonly IAcademicClassManager _classes;
    private readonly IAcademicSectionManager _sections;
    private readonly IAcademicSessionManager _sessions;
    private readonly IEmployeeManager _employees;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAuthorizationService _authorization;
    private readonly IStringLocalizer<SharedResource> _l;
    private readonly ILogger<ClassTeachersController> _logger;

    public ClassTeachersController(IClassTeacherManager classTeachers, IAcademicClassManager classes,
        IAcademicSectionManager sections, IAcademicSessionManager sessions, IEmployeeManager employees,
        UserManager<ApplicationUser> users, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<ClassTeachersController> logger)
    {
        _classTeachers = classTeachers;
        _classes = classes;
        _sections = sections;
        _sessions = sessions;
        _employees = employees;
        _users = users;
        _authorization = authorization;
        _l = localizer;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Policy = "IndexClassTeachersPolicy")]
    public async Task<IActionResult> Index()
    {
        var current = await _classTeachers.GetCurrentAsync();
        var sections = await CurrentSectionsAsync(current);
        var vm = new ClassTeacherBoardVM
        {
            CanManage = (await _authorization.AuthorizeAsync(User, "ManageClassTeachersPolicy")).Succeeded
        };

        foreach (var c in (await _classes.GetAllAsync()).Where(c => c.Status).OrderBy(c => c.ClassSerial).ThenBy(c => c.Name))
        {
            var ofClass = current.Where(a => a.ClassId == c.Id).ToList();
            var hasSectionTeachers = ofClass.Any(a => a.SectionId != null);
            var wholeClass = ofClass.FirstOrDefault(a => a.SectionId == null);
            var group = new ClassTeacherBoardVM.ClassGroup { ClassId = c.Id, ClassName = c.Name };

            group.Rows.Add(new ClassTeacherBoardVM.Row
            {
                ClassId = c.Id,
                SectionName = _l["Whole class"],
                Current = wholeClass,
                BlockedReason = hasSectionTeachers ? _l["Has section teachers"] : null
            });
            foreach (var s in sections.Where(s => s.AcademicClassId == c.Id).OrderBy(s => s.Name))
            {
                group.Rows.Add(new ClassTeacherBoardVM.Row
                {
                    ClassId = c.Id,
                    SectionId = s.Id,
                    SectionName = s.Name,
                    Current = ofClass.FirstOrDefault(a => a.SectionId == s.Id),
                    BlockedReason = wholeClass != null ? _l["Whole-class teacher assigned"] : null
                });
            }
            vm.Classes.Add(group);
        }
        return View(vm);
    }

    [HttpGet]
    [Authorize(Policy = "ManageClassTeachersPolicy")]
    public async Task<IActionResult> Assign(int classId, int? sectionId)
    {
        var vm = await BuildAssignAsync(new ClassTeacherAssignVM { ClassId = classId, SectionId = sectionId });
        if (vm == null) return NotFound();
        if (vm.Current != null)
        {
            vm.EmployeeId = vm.Current.EmployeeId;
            vm.CanManageAttendance = vm.Current.CanManageAttendance;
        }
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageClassTeachersPolicy")]
    public async Task<IActionResult> Assign(ClassTeacherAssignVM model)
    {
        var teachers = await EligibleTeacherIdsAsync();
        if (model.EmployeeId <= 0)
            ModelState.AddModelError(nameof(model.EmployeeId), _l["Select a teacher."]);
        else if (!teachers.Contains(model.EmployeeId))
            ModelState.AddModelError(nameof(model.EmployeeId), _l["Only staff with a login in the Teacher role can be class teachers."]);

        if (ModelState.IsValid)
        {
            var result = await _classTeachers.AssignAsync(new ClassTeacherAssignRequest
            {
                ClassId = model.ClassId,
                SectionId = model.SectionId,
                EmployeeId = model.EmployeeId,
                CanManageAttendance = model.CanManageAttendance,
                Note = model.Note
            }, InstituteClock.Now().Date, _users.GetUserId(User));

            if (result.Succeeded)
            {
                _logger.LogInformation("Class teacher {Outcome} by {User}: class {ClassId} section {SectionId} -> employee {EmployeeId} (attendance {Manage})",
                    result.Outcome, User.Identity?.Name, model.ClassId, model.SectionId, model.EmployeeId, model.CanManageAttendance);
                TempData["success"] = result.Outcome switch
                {
                    "Replaced" => _l["The class teacher was replaced. The previous assignment is kept in the history."].Value,
                    "PermissionChanged" => _l["The attendance permission was changed. The earlier setting is kept in the history."].Value,
                    _ => _l["The class teacher was assigned."].Value
                };
                return RedirectToAction(nameof(Index), null, null, $"class-{model.ClassId}");
            }
            ModelState.AddModelError(string.Empty, _l[result.Error]);
        }

        var vm = await BuildAssignAsync(model);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageClassTeachersPolicy")]
    public async Task<IActionResult> Remove(int classId, int? sectionId, string note)
    {
        var result = await _classTeachers.RemoveAsync(classId, sectionId, note, InstituteClock.Now().Date, _users.GetUserId(User));
        if (result.Succeeded)
        {
            _logger.LogInformation("Class teacher removed by {User}: class {ClassId} section {SectionId}", User.Identity?.Name, classId, sectionId);
            TempData["success"] = _l["The class teacher was removed. The assignment is kept in the history."].Value;
        }
        else
        {
            TempData["error"] = _l[result.Error].Value;
        }
        return RedirectToAction(nameof(Index), null, null, $"class-{classId}");
    }

    [HttpGet]
    [Authorize(Policy = "IndexClassTeachersPolicy")]
    public async Task<IActionResult> History(int? classId, int? sectionId, int? employeeId)
    {
        var periods = await _classTeachers.GetHistoryAsync(classId, sectionId, employeeId);
        var classes = (await _classes.GetAllAsync()).OrderBy(c => c.ClassSerial).ThenBy(c => c.Name).ToList();
        var sections = classId.HasValue
            ? (await _sections.GetAllAsync()).Where(s => s.AcademicClassId == classId.Value).OrderBy(s => s.Name).ToList()
            : new List<AcademicSection>();
        var everyone = await _classTeachers.GetHistoryAsync(null, null, null);

        var userIds = periods.SelectMany(p => new[] { p.CreatedBy, p.EndedBy }).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        var userNames = await _users.Users.Where(u => userIds.Contains(u.Id)).Select(u => new { u.Id, u.UserName }).ToListAsync();

        return View(new ClassTeacherHistoryVM
        {
            ClassId = classId,
            SectionId = sectionId,
            EmployeeId = employeeId,
            Periods = periods,
            Classes = classes.Select(c => new SelectListItem(c.Name, c.Id.ToString(CultureInfo.InvariantCulture), c.Id == classId)).ToList(),
            Sections = sections.Select(s => new SelectListItem(s.Name, s.Id.ToString(CultureInfo.InvariantCulture), s.Id == sectionId)).ToList(),
            Teachers = everyone.GroupBy(p => p.EmployeeId).Select(g => g.First())
                .OrderBy(p => p.EmployeeName)
                .Select(p => new SelectListItem(p.EmployeeName, p.EmployeeId.ToString(CultureInfo.InvariantCulture), p.EmployeeId == employeeId))
                .ToList(),
            UserNames = userNames.ToDictionary(u => u.Id, u => u.UserName)
        });
    }

    private async Task<ClassTeacherAssignVM> BuildAssignAsync(ClassTeacherAssignVM vm)
    {
        var cls = (await _classes.GetAllAsync()).FirstOrDefault(c => c.Id == vm.ClassId);
        if (cls == null) return null;
        AcademicSection section = null;
        if (vm.SectionId.HasValue)
        {
            section = (await _sections.GetAllAsync()).FirstOrDefault(s => s.Id == vm.SectionId.Value && s.AcademicClassId == vm.ClassId);
            if (section == null) return null;
        }

        var ofClass = (await _classTeachers.GetCurrentAsync()).Where(a => a.ClassId == vm.ClassId).ToList();
        vm.ClassName = cls.Name;
        vm.SectionName = section?.Name;
        vm.Current = ofClass.FirstOrDefault(a => a.SectionId == vm.SectionId);
        vm.BlockedReason = vm.SectionId == null
            ? (ofClass.Any(a => a.SectionId != null) ? _l["This class has section teachers. Remove them first to assign one teacher for the whole class."] : null)
            : (ofClass.Any(a => a.SectionId == null) ? _l["This class has a teacher for the whole class. Remove that teacher first to assign section teachers."] : null);

        var ids = await EligibleTeacherIdsAsync();
        vm.Teachers = (await _employees.GetAllAsync())
            .Where(e => e.Status && ids.Contains(e.Id))
            .OrderBy(e => e.EmployeeName)
            .Select(e => new SelectListItem(string.IsNullOrWhiteSpace(e.Phone) ? e.EmployeeName : $"{e.EmployeeName} ({e.Phone})",
                e.Id.ToString(CultureInfo.InvariantCulture), e.Id == vm.EmployeeId))
            .ToList();
        return vm;
    }

    /// <summary>Employee ids whose login is in the Teacher role.</summary>
    private async Task<HashSet<int>> EligibleTeacherIdsAsync() =>
        (await _users.GetUsersInRoleAsync(TeacherRole))
            .Where(u => u.UserType == 'e' && u.ReferenceId > 0)
            .Select(u => u.ReferenceId)
            .ToHashSet();

    /// <summary>Active sections of the current session, plus any section that still has a teacher.</summary>
    private async Task<List<AcademicSection>> CurrentSectionsAsync(IReadOnlyCollection<ClassTeacherAssignmentInfo> current)
    {
        var session = await _sessions.GetCurrentAcademicSessionAsync();
        var assigned = current.Where(a => a.SectionId != null).Select(a => a.SectionId.Value).ToHashSet();
        return (await _sections.GetAllAsync())
            .Where(s => assigned.Contains(s.Id) || (s.Status && (session == null || s.AcademicSessionId == session.Id)))
            .ToList();
    }
}
