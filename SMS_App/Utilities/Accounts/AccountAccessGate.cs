using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SMS.BLL.Contracts;
using SMS.BLL.MultiTenancy;
using SMS.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts;

/// <summary>
/// Decides whether a login may be used: an account linked to an inactive student
/// (UserType 's') or employee (UserType 'e') may not sign in, and its open sessions and
/// mobile tokens stop working. Accounts not linked to a person (ReferenceId 0, e.g. a new
/// school's admin) are always allowed, as is an account whose person record is missing.
/// </summary>
public interface IAccountAccessGate
{
    /// <summary>Fresh check against the database; used at sign-in and token refresh.</summary>
    Task<bool> IsActiveAsync(ApplicationUser user);

    /// <summary>
    /// Per-request check for an already signed-in user, cached briefly per school and user
    /// so pages do not query the database on every request.
    /// </summary>
    Task<bool> IsActiveCachedAsync(string userId);

    /// <summary>
    /// Call after a student's / employee's status changes: drops the cached answer for their
    /// login, so the change applies on their next click instead of after the cache expires.
    /// </summary>
    Task ForgetAsync(char userType, int referenceId);
}

public class AccountAccessGate : IAccountAccessGate
{
    /// <summary>How long a signed-in user's answer is reused unless a status change drops it.</summary>
    public static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(2);

    private readonly IStudentManager _studentManager;
    private readonly IEmployeeManager _employeeManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;
    private readonly ITenantContext _tenant;

    public AccountAccessGate(IStudentManager studentManager, IEmployeeManager employeeManager,
        UserManager<ApplicationUser> userManager, IMemoryCache cache, ITenantContext tenant)
    {
        _studentManager = studentManager;
        _employeeManager = employeeManager;
        _userManager = userManager;
        _cache = cache;
        _tenant = tenant;
    }

    public async Task<bool> IsActiveAsync(ApplicationUser user)
    {
        if (user == null || user.ReferenceId <= 0)
            return true;

        switch (user.UserType)
        {
            case 's':
                var student = await _studentManager.FindAsync(s => s.Id == user.ReferenceId);
                return student?.Status ?? true;
            case 'e':
                var employee = await _employeeManager.FindAsync(e => e.Id == user.ReferenceId);
                return employee?.Status ?? true;
            default:
                return true;
        }
    }

    public async Task<bool> IsActiveCachedAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return true;

        var key = CacheKey(userId);
        if (_cache.TryGetValue(key, out bool active))
            return active;

        // A deleted account is left to the security-stamp check.
        var user = await _userManager.FindByIdAsync(userId);
        active = await IsActiveAsync(user);
        _cache.Set(key, active, CacheLifetime);
        return active;
    }

    public async Task ForgetAsync(char userType, int referenceId)
    {
        var userIds = await _userManager.Users
            .Where(u => u.UserType == userType && u.ReferenceId == referenceId)
            .Select(u => u.Id)
            .ToListAsync();
        foreach (var userId in userIds)
            _cache.Remove(CacheKey(userId));
    }

    private string CacheKey(string userId) => _tenant.Scoped($"account-active:{userId}");
}
