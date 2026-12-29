using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.Security;
using SMS_App.Utilities.Accounts;
using SMS_App.Utilities.LoggerService;
using SMS_App.ViewModels.TwoFactor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Admin › Security Setup › Two-Step Sign-in: whether the school uses authenticator-app codes at sign-in
/// (off / optional / required for chosen roles), whether "remember this device" and password reset with the
/// app are allowed, and a reset for a user who lost their phone.
/// </summary>
[Authorize(Policy = "ManageTwoFactorPolicy")]
public class TwoFactorSettingsController : Controller
{
    private readonly ITwoFactorSettingManager _manager;
    private readonly TwoFactorSettingsCache _cache;
    private readonly TwoFactorUserStatus _status;
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly IAppLogger _log;
    private readonly IStringLocalizer<SharedResource> L;

    public TwoFactorSettingsController(ITwoFactorSettingManager manager, TwoFactorSettingsCache cache, TwoFactorUserStatus status,
        UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IStringLocalizer<SharedResource> localizer,
        IAppLogger log = null)
    {
        _manager = manager;
        _cache = cache;
        _status = status;
        _users = users;
        _roles = roles;
        _log = log;
        L = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string search)
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        var setting = await _manager.GetSettingAsync();
        return View(await BuildAsync(setting, search));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(TwoFactorMode mode, List<string> requiredRoles, bool allowRememberDevice, bool allowPasswordReset)
    {
        var input = new TwoFactorSetting
        {
            Mode = mode,
            RequiredRoles = string.Join(",", requiredRoles ?? new List<string>()),
            AllowRememberDevice = allowRememberDevice,
            AllowPasswordReset = allowPasswordReset
        };
        var result = await _manager.SaveAsync(input, await RoleNamesAsync(), User.Identity?.Name);
        if (!result.Ok)
        {
            TempData["error"] = L[result.Error].Value;
            GlobalUI.PageTitle = "Two-Step Sign-in";
            return View(nameof(Index), await BuildAsync(input, null));
        }
        _cache.Invalidate();
        if (_log != null) await _log.InfoAsync($"{User.Identity?.Name} saved the two-step sign-in setting: {input.Mode} {input.RequiredRoles}");
        TempData["success"] = L["The two-step sign-in setting was saved."].Value;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>For a user who lost their phone: turns their two-step sign-in off and unlocks the login.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetUser(string id, string search)
    {
        var user = string.IsNullOrEmpty(id) ? null : await _users.FindByIdAsync(id);
        if (user == null)
        {
            TempData["error"] = L["The user was not found."].Value;
            return RedirectToAction(nameof(Index), new { search });
        }
        await _users.SetTwoFactorEnabledAsync(user, false);
        await _users.ResetAuthenticatorKeyAsync(user);
        await _users.ResetAccessFailedCountAsync(user);
        await _users.SetLockoutEndDateAsync(user, null);
        _status.Invalidate(user.Id);
        if (_log != null) await _log.InfoAsync($"{User.Identity?.Name} reset two-step sign-in for {user.UserName}.");
        TempData["success"] = L["Two-step sign-in was reset for {0}. They can sign in with the password and set up the app again.", user.UserName].Value;
        return RedirectToAction(nameof(Index), new { search });
    }

    private async Task<List<string>> RoleNamesAsync() =>
        await _roles.Roles.Select(r => r.Name).OrderBy(n => n).ToListAsync();

    private async Task<TwoFactorSettingsVM> BuildAsync(TwoFactorSetting setting, string search)
    {
        search = search?.Trim();
        var query = _users.Users.AsNoTracking();
        query = string.IsNullOrEmpty(search)
            ? query.Where(u => u.TwoFactorEnabled)
            : query.Where(u => u.UserName.Contains(search) || u.Email.Contains(search) || u.PhoneNumber.Contains(search));
        var now = DateTimeOffset.UtcNow;
        var users = await query.OrderBy(u => u.UserName).Take(200)
            .Select(u => new TwoFactorUserRow
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                TwoFactorEnabled = u.TwoFactorEnabled,
                LockedOut = u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd > now
            })
            .ToListAsync();
        return new TwoFactorSettingsVM
        {
            Setting = setting,
            Roles = await RoleNamesAsync(),
            SelectedRoles = SMS.BLL.Managers.TwoFactor.TwoFactorRules.ParseRoles(setting.RequiredRoles),
            Users = users,
            Search = search
        };
    }
}
