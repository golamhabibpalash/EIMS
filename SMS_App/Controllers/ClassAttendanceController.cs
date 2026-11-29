using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.ClassAttendance;
using SMS.Entities.AdditionalModels;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.ClassAttendance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Today's attendance for a whole class or section on one screen. Machine punches are shown
/// read-only; students the machine has not seen can be marked present (with a time) or absent.
/// Uses the same permission as the single-student "Add Attendance" page.
/// </summary>
[Authorize(Policy = "CreateAttendanceMachinesPolicy")]
public class ClassAttendanceController : Controller
{
    private readonly IClassAttendanceManager _classAttendance;
    private readonly IAcademicClassManager _classes;
    private readonly IStringLocalizer<SharedResource> _l;
    private readonly ILogger<ClassAttendanceController> _logger;
    private readonly Func<DateTime> _now;

    [ActivatorUtilitiesConstructor]
    public ClassAttendanceController(IClassAttendanceManager classAttendance, IAcademicClassManager classes,
        IStringLocalizer<SharedResource> localizer, ILogger<ClassAttendanceController> logger)
        : this(classAttendance, classes, localizer, logger, () => InstituteClock.Now())
    {
    }

    /// <param name="now">Institute-local clock; tests pass a fixed one.</param>
    public ClassAttendanceController(IClassAttendanceManager classAttendance, IAcademicClassManager classes,
        IStringLocalizer<SharedResource> localizer, ILogger<ClassAttendanceController> logger, Func<DateTime> now)
    {
        _classAttendance = classAttendance;
        _classes = classes;
        _l = localizer;
        _logger = logger;
        _now = now;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? classId, int? sectionId)
    {
        var now = _now();
        var classes = (await _classes.GetAllAsync())
            .Where(c => c.Status)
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
            Classes = classes
        });
    }

    /// <summary>Students of the class / section with today's attendance (JSON for the page).</summary>
    [HttpGet]
    public async Task<IActionResult> Students(int classId, int? sectionId)
    {
        if (classId <= 0)
            return BadRequest(new { message = _l["Select a class first."].Value });

        var now = _now();
        var rows = await _classAttendance.GetClassAttendanceAsync(classId, sectionId, now);
        return Json(Payload(rows, now));
    }

    [HttpPost]
    [ValidateAntiForgeryToken] // header "RequestVerificationToken"
    public async Task<IActionResult> Save([FromBody] ManualAttendanceRequest request)
    {
        var now = _now();
        ManualAttendanceResult result;
        try
        {
            result = await _classAttendance.SaveAsync(request, now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Class attendance save failed for class {ClassId} section {SectionId} by {User}",
                request?.ClassId, request?.SectionId, User.Identity?.Name);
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

        var rows = await _classAttendance.GetClassAttendanceAsync(request.ClassId, request.SectionId, now);
        return Json(new { succeeded = true, message, attendance = Payload(rows, now) });
    }

    private static object Payload(IEnumerable<ClassAttendanceRow> rows, DateTime now) => new
    {
        date = now.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
        now = now.ToString("HH:mm", CultureInfo.InvariantCulture),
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
