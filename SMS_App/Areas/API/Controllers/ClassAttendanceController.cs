using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.ClassAttendance;
using SMS.Entities.AdditionalModels;
using SMS_App.Areas.API.Models;
using SMS_App.Utilities.ClassTeachers;
using SMS_App.Utilities.Institutes;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Areas.API.Controllers;

/// <summary>
/// Mobile class-attendance: the JWT counterpart of the web <c>ClassAttendanceController</c>.
/// It reuses the same <see cref="IClassAttendanceManager"/> and <see cref="IClassTeacherAccess"/>,
/// so every rule — machine punches are read-only, only today can be written, the day is taken
/// from the institute clock, and who may view vs. manage a class/section — stays on the server.
/// A class teacher sees only their class/section; staff with "Create Attendance" see every class.
/// </summary>
[Area("API")]
[Route("API/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class ClassAttendanceController : ControllerBase
{
    private readonly IClassAttendanceManager _classAttendance;
    private readonly IAcademicClassManager _classes;
    private readonly IAcademicSectionManager _sections;
    private readonly IAcademicSessionManager _sessions;
    private readonly IClassTeacherAccess _access;
    private readonly ILogger<ClassAttendanceController> _logger;

    public ClassAttendanceController(
        IClassAttendanceManager classAttendance,
        IAcademicClassManager classes,
        IAcademicSectionManager sections,
        IAcademicSessionManager sessions,
        IClassTeacherAccess access,
        ILogger<ClassAttendanceController> logger)
    {
        _classAttendance = classAttendance;
        _classes = classes;
        _sections = sections;
        _sessions = sessions;
        _access = access;
        _logger = logger;
    }

    /// <summary>
    /// GET /API/ClassAttendance/my-classes — the classes (and the sections of each) the signed-in
    /// user may take attendance for, plus the institute clock the roster screen anchors to.
    /// </summary>
    [HttpGet("my-classes")]
    public async Task<IActionResult> MyClasses()
    {
        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.HasAny)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not a class teacher and cannot take attendance." });

        var now = InstituteClock.Now();
        var session = await _sessions.GetCurrentAcademicSessionAsync();

        var classes = new List<AttendanceClassDto>();
        foreach (var c in (await _classes.GetAllAsync())
                     .Where(c => c.Status && (scope.SeesAllClasses || scope.Assignments.Any(a => a.ClassId == c.Id)))
                     .OrderBy(c => c.ClassSerial)
                     .ThenBy(c => c.Name))
        {
            // Whole class = full access or a whole-class (section-less) assignment; a section
            // teacher may open only their own sections, never the "all sections" view.
            var whole = scope.CanView(c.Id, null);
            List<AttendanceSectionDto> sections;
            if (whole)
            {
                sections = (await _sections.GetAllByClassWithSessionId(c.Id, session?.Id ?? 0))
                    .Where(s => s.Status)
                    .OrderBy(s => s.Name)
                    .Select(s => new AttendanceSectionDto { Id = s.Id, Name = s.Name })
                    .ToList();
            }
            else
            {
                sections = scope.Assignments
                    .Where(a => a.ClassId == c.Id && a.SectionId != null)
                    .OrderBy(a => a.SectionName)
                    .Select(a => new AttendanceSectionDto { Id = a.SectionId.Value, Name = a.SectionName })
                    .ToList();
            }

            classes.Add(new AttendanceClassDto
            {
                Id = c.Id,
                Name = c.Name,
                WholeClass = whole,
                Sections = sections,
            });
        }

        return Ok(new MyAttendanceClassesDto
        {
            FullAccess = scope.ManageAll,
            Today = now.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
            TodayDisplay = now.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture),
            Now = now.ToString("HH:mm", CultureInfo.InvariantCulture),
            Classes = classes,
        });
    }

    /// <summary>
    /// GET /API/ClassAttendance/students?classId=&amp;sectionId=&amp;date= — the roster with the day's
    /// attendance. Empty/omitted date = today. Earlier days are view-only; a future day is refused.
    /// </summary>
    [HttpGet("students")]
    public async Task<IActionResult> Students(int classId, int? sectionId, string date)
    {
        if (classId <= 0)
            return BadRequest(new { message = "Select a class first." });

        var now = InstituteClock.Now();
        var day = now.Date;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateTime.TryParseExact(date, ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var asked))
                return BadRequest(new { message = "Enter a valid date." });
            if (asked.Date > now.Date)
                return BadRequest(new { message = "Attendance for a future date cannot be shown." });
            day = asked.Date;
        }

        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.CanView(classId, sectionId))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "You are not the class teacher of this class or section." });

        var rows = await _classAttendance.GetClassAttendanceAsync(classId, sectionId, day);
        var canManage = day == now.Date && scope.CanManage(classId, sectionId);
        return Ok(Roster(rows, now, day, classId, sectionId, canManage));
    }

    /// <summary>
    /// POST /API/ClassAttendance/save — record present/absent (with a time) for today only. Machine
    /// punches are left untouched; the response carries the refreshed roster so the app re-renders.
    /// </summary>
    [HttpPost("save")]
    public async Task<IActionResult> Save([FromBody] ManualAttendanceRequest request)
    {
        if (request == null || request.ClassId <= 0)
            return BadRequest(new { succeeded = false, message = "Select a class first." });

        var scope = await _access.GetAttendanceScopeAsync(User);
        if (!scope.CanManage(request.ClassId, request.SectionId))
        {
            _logger.LogWarning("Mobile class attendance save refused for {User}: no management right on class {ClassId} section {SectionId}",
                User.Identity?.Name, request.ClassId, request.SectionId);
            return StatusCode(StatusCodes.Status403Forbidden,
                new { succeeded = false, message = "You may view this class's attendance but not change it." });
        }

        var now = InstituteClock.Now();
        ManualAttendanceResult result;
        try
        {
            result = await _classAttendance.SaveAsync(request, now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Mobile class attendance save failed for class {ClassId} section {SectionId} by {User}",
                request.ClassId, request.SectionId, User.Identity?.Name);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { succeeded = false, message = "The attendance could not be saved. Please try again." });
        }

        if (!result.Succeeded)
            return BadRequest(new { succeeded = false, message = result.Error, studentId = result.ErrorStudentId });

        _logger.LogInformation(
            "Mobile class attendance saved by {User} for class {ClassId} section {SectionId} on {Day}: {Present} present, {Retimed} re-timed, {Absent} absent, {Machine} machine-punched skipped",
            User.Identity?.Name, request.ClassId, request.SectionId,
            now.Date.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
            result.MarkedPresent, result.TimeUpdated, result.MarkedAbsent, result.SkippedMachine);

        var rows = await _classAttendance.GetClassAttendanceAsync(request.ClassId, request.SectionId, now.Date);
        return Ok(new ClassAttendanceSaveResultDto
        {
            Succeeded = true,
            Message = BuildMessage(result),
            MarkedPresent = result.MarkedPresent,
            TimeUpdated = result.TimeUpdated,
            MarkedAbsent = result.MarkedAbsent,
            SkippedMachine = result.SkippedMachine,
            Attendance = Roster(rows, now, now.Date, request.ClassId, request.SectionId, canManage: true),
        });
    }

    private static string BuildMessage(ManualAttendanceResult r)
    {
        var message = $"Attendance saved: {r.MarkedPresent} marked present, {r.TimeUpdated} time changed, {r.MarkedAbsent} marked absent.";
        if (r.SkippedMachine > 0)
            message += $" {r.SkippedMachine} student(s) were already punched on the machine and were left unchanged.";
        return message;
    }

    private static ClassAttendanceRosterDto Roster(
        IEnumerable<ClassAttendanceRow> rows, DateTime now, DateTime day, int classId, int? sectionId, bool canManage) => new()
    {
        ClassId = classId,
        SectionId = sectionId,
        Date = day.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
        Today = now.ToString(ClassAttendanceManager.DateFormat, CultureInfo.InvariantCulture),
        Now = now.ToString("HH:mm", CultureInfo.InvariantCulture),
        CanManage = canManage,
        Students = rows.Select(r => new ClassAttendanceStudentDto
        {
            Id = r.Student.StudentId,
            Name = r.Student.Name,
            NameBangla = r.Student.NameBangla,
            Roll = r.Student.ClassRoll,
            UniqueId = r.Student.UniqueId,
            ClassName = r.Student.ClassName,
            SectionName = r.Student.SectionName,
            PhotoUrl = string.IsNullOrWhiteSpace(r.Student.Photo) ? null : "/Images/Student/" + r.Student.Photo,
            Source = r.Source switch
            {
                AttendanceSource.Machine => "machine",
                AttendanceSource.Manual => "manual",
                _ => "none",
            },
            IsPresent = r.IsPresent,
            Time = r.PunchTime?.ToString("HH:mm", CultureInfo.InvariantCulture),
            TimeDisplay = r.PunchTime?.ToString("hh:mm tt", CultureInfo.InvariantCulture),
            Locked = r.Source == AttendanceSource.Machine,
        }).ToList(),
    };
}
