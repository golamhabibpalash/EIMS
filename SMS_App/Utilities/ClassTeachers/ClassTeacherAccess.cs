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
    public static readonly AttendanceScope None = new(false, Array.Empty<ClassTeacherAssignmentInfo>());

    public AttendanceScope(bool full, IReadOnlyList<ClassTeacherAssignmentInfo> assignments)
    {
        Full = full;
        Assignments = assignments;
    }

    /// <summary>School-wide attendance permission: every class, view and manage.</summary>
    public bool Full { get; }

    /// <summary>The user's current class teacher periods (empty for full-access staff).</summary>
    public IReadOnlyList<ClassTeacherAssignmentInfo> Assignments { get; }

    public bool HasAny => Full || Assignments.Count > 0;

    /// <summary>
    /// A whole-class assignment covers the class and every section of it; a section assignment
    /// covers only that section (not the "all sections" view of its class).
    /// </summary>
    private ClassTeacherAssignmentInfo Covering(int classId, int? sectionId) =>
        Assignments.FirstOrDefault(a => a.ClassId == classId && (a.SectionId == null || a.SectionId == sectionId));

    public bool CanView(int classId, int? sectionId) => Full || Covering(classId, sectionId) != null;

    public bool CanManage(int classId, int? sectionId) => Full || Covering(classId, sectionId)?.CanManageAttendance == true;
}

public interface IClassTeacherAccess
{
    Task<AttendanceScope> GetAttendanceScopeAsync(ClaimsPrincipal user);

    /// <summary>The signed-in employee's current class teacher periods (empty when none).</summary>
    Task<IReadOnlyList<ClassTeacherAssignmentInfo>> GetMyAssignmentsAsync(ClaimsPrincipal user);
}

public class ClassTeacherAccess : IClassTeacherAccess
{
    /// <summary>The policy that already grants school-wide attendance on the existing screens.</summary>
    public const string FullAttendancePolicy = "CreateAttendanceMachinesPolicy";

    private readonly IAuthorizationService _authorization;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IClassTeacherManager _classTeachers;
    private readonly ILogger<ClassTeacherAccess> _logger;

    public ClassTeacherAccess(IAuthorizationService authorization, UserManager<ApplicationUser> users,
        IClassTeacherManager classTeachers, ILogger<ClassTeacherAccess> logger)
    {
        _authorization = authorization;
        _users = users;
        _classTeachers = classTeachers;
        _logger = logger;
    }

    public async Task<AttendanceScope> GetAttendanceScopeAsync(ClaimsPrincipal user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return AttendanceScope.None;
        if ((await _authorization.AuthorizeAsync(user, FullAttendancePolicy)).Succeeded)
            return new AttendanceScope(true, Array.Empty<ClassTeacherAssignmentInfo>());
        return new AttendanceScope(false, await GetMyAssignmentsAsync(user));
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
