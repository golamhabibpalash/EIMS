using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.ClassAttendance;
using SMS.Entities.AdditionalModels;
using SMS_App.Utilities.ClassTeachers;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.ClassAttendance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Attendance for a whole class or section on one screen. Machine punches are read-only;
/// students the machine has not seen can be marked present (with a time) or absent - today only.
/// Earlier days can be viewed, never changed.
///
/// Who may do what is decided per request by <see cref="IClassTeacherAccess"/>:
/// staff with the school-wide "Create Attendance" permission see and manage every class;
/// a class teacher sees only their current class / section, and may change it only when the
/// assignment allows attendance management. Every action re-checks on the server.
/// </summary>
[Authorize]
public class ClassAttendanceController : Controller
{
    private readonly IClassAttendanceManager _classAttendance;
    private readonly IAcademicClassManager _classes;
    private readonly IAcademicSectionManager _sections;
    private readonly IAcademicSessionManager _sessions;
    private readonly IClassTeacherAccess _access;
    private readonly IStringLocalizer<SharedResource> _l;
    private readonly ILogger<ClassAttendanceController> _logger;
    private readonly Func<DateTime> _now;

    [ActivatorUtilitiesConstructor]
    public ClassAttendanceController(IClassAttendanceManager classAttendance, IAcademicClassManager classes,
        IAcademicSectionManager sections, IAcademicSessionManager sessions,
        IClassTeacherAccess access, IStringLocalizer<SharedResource> localizer, ILogger<ClassAttendanceController> logger)
        : this(classAttendance, classes, sections, sessions, access, localizer, logger, () => InstituteClock.Now())
    {
    }

    /// <param name="now">Institute-local clock; tests pass a fixed one.</param>
    public ClassAttendanceController(IClassAttendanceManager classAttendance, IAcademicClassManager classes,
        IAcademicSectionManager sections, IAcademicSessionManager sessions,
        IClassTeacherAccess access, IStringLocalizer<SharedResource> localizer, ILogger<ClassAttendanceController> logger,
        Func<DateTime> now)
    {
        _classAttendance = classAttendance;
        _classes = classes;
        _sections = sections;
        _sessions = sessions;
        _access = access;
        _l = localizer;
        _logger = logger;
        _now = now;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? classId, int? sectionId)
    {
        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.HasAny)
            return Forbid();

        var now = _now();
        var classes = (await _classes.GetAllAsync())
            .Where(c => c.Status && (scope.SeesAllClasses || scope.Assignments.Any(a => a.ClassId == c.Id)))
            .OrderBy(c => c.ClassSerial)
            .ThenBy(c => c.Name)
            .Select(c => new SelectListItem(c.Name, c.Id.ToString(CultureInfo.InvariantCulture), c.Id == classId))
            .ToList();

        return View(new ClassAttendanceIndexVM
        {
            Today = now.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
            TodayDisplay = now.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture),
            Now = now.ToString("HH:mm", CultureInfo.InvariantCulture),
            ClassId = classId,
            SectionId = sectionId,
            Classes = classes,
            FullAccess = scope.ManageAll
        });
    }

    /// <summary>
    /// Sections of a class this user may open (JSON). Everyone with access to the whole class gets
    /// every section of the current session; a section teacher gets only their own sections.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Sections(int classId)
    {
        var scope = await _access.GetAttendanceScopeAsync(User);
        var whole = scope.CanView(classId, null);
        var own = scope.Assignments.Where(a => a.ClassId == classId && a.SectionId != null)
            .Select(a => new { id = a.SectionId.Value, name = a.SectionName }).ToList();
        if (!whole && own.Count == 0)
            return StatusCode(403, new { message = _l["You are not the class teacher of this class or section."].Value });

        if (!whole)
            return Json(new { wholeClass = false, sections = own.OrderBy(s => s.name) });

        var session = await _sessions.GetCurrentAcademicSessionAsync();
        var sections = (await _sections.GetAllByClassWithSessionId(classId, session?.Id ?? 0))
            .Where(s => s.Status)
            .OrderBy(s => s.Name)
            .Select(s => new { id = s.Id, name = s.Name });
        return Json(new { wholeClass = true, sections });
    }

    /// <summary>Students of the class / section with the day's attendance (JSON for the page).</summary>
    /// <param name="date">yyyy-MM-dd; empty = today. Earlier days are view-only; later days are refused.</param>
    [HttpGet]
    public async Task<IActionResult> Students(int classId, int? sectionId, string date)
    {
        if (classId <= 0)
            return BadRequest(new { message = _l["Select a class first."].Value });

        var now = _now();
        var day = now.Date;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateTime.TryParseExact(date, ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var asked))
                return BadRequest(new { message = _l["Enter a valid date."].Value });
            if (asked.Date > now.Date)
                return BadRequest(new { message = _l["Attendance for a future date cannot be shown."].Value });
            day = asked.Date;
        }

        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.CanView(classId, sectionId))
            return StatusCode(403, new { message = _l["You are not the class teacher of this class or section."].Value });

        var rows = await _classAttendance.GetClassAttendanceAsync(classId, sectionId, day);
        var canManage = day == now.Date && scope.CanManage(classId, sectionId);
        return Json(Payload(rows, now, day, canManage));
    }

    [HttpPost]
    [ValidateAntiForgeryToken] // header "RequestVerificationToken"
    public async Task<IActionResult> Save([FromBody] ManualAttendanceRequest request)
    {
        if (request == null || request.ClassId <= 0)
            return BadRequest(new { succeeded = false, message = _l["Select a class first."].Value });

        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.CanManage(request.ClassId, request.SectionId))
        {
            _logger.LogWarning("Class attendance save refused for {User}: no management right on class {ClassId} section {SectionId}",
                User.Identity?.Name, request.ClassId, request.SectionId);
            return StatusCode(403, new { succeeded = false, message = _l["You may view this class's attendance but not change it."].Value });
        }

        var now = _now();
        ManualAttendanceResult result;
        try
        {
            result = await _classAttendance.SaveAsync(request, now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Class attendance save failed for class {ClassId} section {SectionId} by {User}",
                request.ClassId, request.SectionId, User.Identity?.Name);
            return StatusCode(500, new { succeeded = false, message = _l["The attendance could not be saved. Please try again."].Value });
        }

        if (!result.Succeeded)
            return BadRequest(new { succeeded = false, message = _l[result.Error].Value, studentId = result.ErrorStudentId });

        _logger.LogInformation(
            "Class attendance saved by {User} for class {ClassId} section {SectionId} on {Day}: {Present} present, {Retimed} re-timed, {Absent} absent, {Machine} machine-punched skipped",
            User.Identity?.Name, request.ClassId, request.SectionId, now.Date.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
            result.MarkedPresent, result.TimeUpdated, result.MarkedAbsent, result.SkippedMachine);

        var message = _l["Attendance saved: {0} marked present, {1} time changed, {2} marked absent.",
            result.MarkedPresent, result.TimeUpdated, result.MarkedAbsent].Value;
        if (result.SkippedMachine > 0)
            message += " " + _l["{0} student(s) were already punched on the machine and were left unchanged.", result.SkippedMachine].Value;

        var rows = await _classAttendance.GetClassAttendanceAsync(request.ClassId, request.SectionId, now.Date);
        return Json(new { succeeded = true, message, attendance = Payload(rows, now, now.Date, canManage: true) });
    }

    private static object Payload(IEnumerable<ClassAttendanceRow> rows, DateTime now, DateTime day, bool canManage) => new
    {
        date = day.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
        today = now.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
        now = now.ToString("HH:mm", CultureInfo.InvariantCulture),
        canManage,
        students = rows.Select(r => new
        {
            id = r.Student.StudentId,
            name = r.Student.Name,
            nameBangla = r.Student.NameBangla,
            roll = r.Student.ClassRoll,
            uniqueId = r.Student.UniqueId,
            className = r.Student.ClassName,
            sectionName = r.Student.SectionName,
            photo = string.IsNullOrWhiteSpace(r.Student.Photo) ? null : "/Images/Student/" + r.Student.Photo,
            source = r.Source switch
            {
                AttendanceSource.Machine => "machine",
                AttendanceSource.Manual => "manual",
                _ => "none"
            },
            time = r.PunchTime?.ToString("HH:mm", CultureInfo.InvariantCulture),
            timeDisplay = r.PunchTime?.ToString("hh:mm tt", CultureInfo.InvariantCulture)
        })
    };
}
