using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Utilities.ClassTeachers;

/// <summary>
/// What attendance a user may see and change on the class attendance screen.
/// Staff with the school-wide "Create Attendance" permission: every class, full control.
/// Anyone else: only the classes / sections they are the current class teacher of, and only
/// view unless that assignment has attendance management switched on.
/// Read from the database on every request (never cached), so replacing or removing a
/// teacher, or switching the permission off, takes effect on their next click.
/// </summary>
public sealed class AttendanceScope
{
    public static readonly AttendanceScope None = new(false, false, Array.Empty<ClassTeacherAssignmentInfo>());

    public AttendanceScope(bool viewAll, bool manageAll, IReadOnlyList<ClassTeacherAssignmentInfo> assignments)
    {
        ViewAll = viewAll;
        ManageAll = manageAll;
        Assignments = assignments;
    }

    /// <summary>
    /// School-wide attendance VIEW ("Create Attendance" permission): may open every class, but may
    /// only change the classes they are the class teacher of - holding this permission no longer
    /// grants editing of a class the user does not teach.
    /// </summary>
    public bool ViewAll { get; }

    /// <summary>
    /// School-wide attendance MANAGE: an admin / super-admin while the "admins may edit attendance"
    /// setting is on. May view and change every class.
    /// </summary>
    public bool ManageAll { get; }

    /// <summary>The user's current class teacher periods (empty for manage-all staff).</summary>
    public IReadOnlyList<ClassTeacherAssignmentInfo> Assignments { get; }

    public bool HasAny => ViewAll || ManageAll || Assignments.Count > 0;

    /// <summary>May open any class in the picker (not just their own class-teacher classes).</summary>
    public bool SeesAllClasses => ViewAll || ManageAll;

    /// <summary>
    /// A whole-class assignment covers the class and every section of it; a section assignment
    /// covers only that section (not the "all sections" view of its class).
    /// </summary>
    private ClassTeacherAssignmentInfo Covering(int classId, int? sectionId) =>
        Assignments.FirstOrDefault(a => a.ClassId == classId && (a.SectionId == null || a.SectionId == sectionId));

    public bool CanView(int classId, int? sectionId) => ViewAll || ManageAll || Covering(classId, sectionId) != null;

    public bool CanManage(int classId, int? sectionId) => ManageAll || Covering(classId, sectionId)?.CanManageAttendance == true;
}

public interface IClassTeacherAccess
{
    Task<AttendanceScope> GetAttendanceScopeAsync(ClaimsPrincipal user);

    /// <summary>The signed-in employee's current class teacher periods (empty when none).</summary>
    Task<IReadOnlyList<ClassTeacherAssignmentInfo>> GetMyAssignmentsAsync(ClaimsPrincipal user);
}

public class ClassTeacherAccess : IClassTeacherAccess
{
    /// <summary>The permission that grants school-wide attendance VIEW on the existing screens.</summary>
    public const string FullAttendancePolicy = "CreateAttendanceMachinesPolicy";

    /// <summary>
    /// ApplicationSettings row (ShortName) whose IsActive decides whether admins / super-admins may
    /// edit and assign class attendance. Absent = on, so existing schools behave as before.
    /// </summary>
    public const string AdminAttendanceEditSetting = "ADMIN_CLASS_ATTENDANCE_EDIT";

    private static readonly string[] ManageAllRoles = { "SuperAdmin", "Admin" };

    private readonly IAuthorizationService _authorization;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IClassTeacherManager _classTeachers;
    private readonly IApplicationSettingsManager _settings;
    private readonly ILogger<ClassTeacherAccess> _logger;

    public ClassTeacherAccess(IAuthorizationService authorization, UserManager<ApplicationUser> users,
        IClassTeacherManager classTeachers, IApplicationSettingsManager settings, ILogger<ClassTeacherAccess> logger)
    {
        _authorization = authorization;
        _users = users;
        _classTeachers = classTeachers;
        _settings = settings;
        _logger = logger;
    }

    public async Task<AttendanceScope> GetAttendanceScopeAsync(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return AttendanceScope.None;

        // "Create Attendance" still lets a user see every class, but no longer lets them change a
        // class they are not the teacher of.
        bool viewAll = (await _authorization.AuthorizeAsync(user, FullAttendancePolicy)).Succeeded;

        // Admins / super-admins may edit any class only while the school leaves the setting on.
        bool manageAll = ManageAllRoles.Any(user.IsInRole) && await AdminAttendanceEditEnabledAsync();

        // Manage-all staff don't need their class-teacher rows; everyone else does, so a class
        // teacher can still edit their own class even if they also hold the view-all permission.
        var assignments = manageAll ? Array.Empty<ClassTeacherAssignmentInfo>() : await GetMyAssignmentsAsync(user);
        return new AttendanceScope(viewAll, manageAll, assignments);
    }

    /// <summary>Reads the admin attendance-edit setting; defaults to enabled when unset or unreadable.</summary>
    private async Task<bool> AdminAttendanceEditEnabledAsync()
    {
        try
        {
            var all = await _settings.GetAllAsync();
            var row = all.FirstOrDefault(s =>
                string.Equals(s.ShortName, AdminAttendanceEditSetting, StringComparison.OrdinalIgnoreCase));
            return row == null || row.IsActive;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read the admin attendance-edit setting; defaulting to enabled.");
            return true;
        }
    }

    public async Task<IReadOnlyList<ClassTeacherAssignmentInfo>> GetMyAssignmentsAsync(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return Array.Empty<ClassTeacherAssignmentInfo>();
        var account = await _users.GetUserAsync(user);
        if (account == null || account.UserType != 'e' || account.ReferenceId <= 0)
            return Array.Empty<ClassTeacherAssignmentInfo>();
        try
        {
            return await _classTeachers.GetCurrentForEmployeeAsync(account.ReferenceId);
        }
        catch (Exception ex)
        {
            // e.g. the ClassTeachers schema script has not been run on this school yet: no
            // assignment-based access, but every other page keeps working.
            _logger.LogWarning(ex, "Class teacher assignments could not be read for user {UserId}", account.Id);
            return Array.Empty<ClassTeacherAssignmentInfo>();
        }
    }
}
