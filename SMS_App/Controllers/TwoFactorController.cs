using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using QRCoder;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.TwoFactor;
using SMS.Entities;
using SMS_App.Utilities.Accounts;
using SMS_App.Utilities.GeoRestriction;
using SMS_App.Utilities.LoggerService;
using SMS_App.ViewModels.TwoFactor;
using System;
using System.Linq;
using System.Threading.Tasks;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace SMS_App.Controllers;

/// <summary>
/// Two-step sign-in for the signed-in user (set up an authenticator app, recovery codes, turn it off) and the
/// second sign-in step (<see cref="Verify"/>). The key and codes are Identity's own; the school's setting
/// (<see cref="TwoFactorSettingsCache"/>) decides whether it is off, optional or required for a role.
/// No permission: every login may manage its own.
/// </summary>
public class TwoFactorController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly TwoFactorSettingsCache _settings;
    private readonly TwoFactorUserStatus _status;
    private readonly IInstituteManager _institutes;
    private readonly IAppLogger _log;
    private readonly IStringLocalizer<SharedResource> L;

    public TwoFactorController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
        TwoFactorSettingsCache settings, TwoFactorUserStatus status, IInstituteManager institutes,
        IStringLocalizer<SharedResource> localizer, IAppLogger log = null)
    {
        _users = users;
        _signIn = signIn;
        _settings = settings;
        _status = status;
        _institutes = institutes;
        _log = log;
        L = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Accounts");
        var setting = await _settings.GetAsync();
        var roles = await _users.GetRolesAsync(user);
        return View(new TwoFactorIndexVM
        {
            Mode = setting.Mode,
            IsEnabled = user.TwoFactorEnabled,
            IsRequired = TwoFactorRules.IsRequiredFor(setting, roles),
            CanTurnOff = TwoFactorRules.CanTurnOff(setting, roles),
            RecoveryCodesLeft = user.TwoFactorEnabled ? await _users.CountRecoveryCodesAsync(user) : 0,
            DeviceRemembered = user.TwoFactorEnabled && await _signIn.IsTwoFactorClientRememberedAsync(user)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Setup(bool required = false)
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Accounts");
        if (!TwoFactorRules.IsOn(await _settings.GetAsync()))
        {
            TempData["error"] = L["Two-step sign-in is turned off for this school."].Value;
            return RedirectToAction(nameof(Index));
        }
        if (user.TwoFactorEnabled) return RedirectToAction(nameof(Index));
        if (string.IsNullOrEmpty(await _users.GetAuthenticatorKeyAsync(user)))
        {
            await _users.ResetAuthenticatorKeyAsync(user);
            // The new key changes the security stamp: sign this browser in again and reload, so the page is
            // drawn with the new sign-in (the old one has no menu permissions left on this request).
            await _signIn.RefreshSignInAsync(user);
            return RedirectToAction(nameof(Setup), new { required });
        }
        return View(await SetupModelAsync(user, required));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Setup(TwoFactorSetupVM model)
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Accounts");
        if (!TwoFactorRules.IsOn(await _settings.GetAsync()) || user.TwoFactorEnabled) return RedirectToAction(nameof(Index));

        var code = TwoFactorRules.NormaliseAppCode(model.Code);
        var valid = code.Length == 6 && await _users.VerifyTwoFactorTokenAsync(
            user, _users.Options.Tokens.AuthenticatorTokenProvider, code);
        if (!valid)
        {
            ModelState.AddModelError(nameof(model.Code), L["The code is not correct. Check the time on your phone and try the newest code."]);
            return View(await SetupModelAsync(user, model.Required));
        }

        await _users.SetTwoFactorEnabledAsync(user, true);
        // A few wrong codes lock the login for a few minutes (older logins may have locking switched off).
        await _users.SetLockoutEnabledAsync(user, true);
        var codes = await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, TwoFactorRules.RecoveryCodeCount);
        await AfterChangeAsync(user, "turned on two-step sign-in");
        TempData["setupRequired"] = model.Required;
        return ShowCodes(codes, justEnabled: true);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecoveryCodes()
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Accounts");
        if (!user.TwoFactorEnabled) return RedirectToAction(nameof(Index));
        var codes = await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, TwoFactorRules.RecoveryCodeCount);
        await Log($"{user.UserName} made new two-step sign-in recovery codes.");
        return ShowCodes(codes, justEnabled: false);
    }

    /// <summary>Shows the codes kept by <see cref="ShowCodes"/> once; a reload finds none and goes back.</summary>
    [HttpGet]
    public IActionResult Codes()
    {
        GlobalUI.PageTitle = "Two-Step Sign-in";
        if (TempData["recoveryCodes"] is not string codes) return RedirectToAction(nameof(Index));
        var justEnabled = TempData["justEnabled"] is bool on && on;
        var model = new TwoFactorCodesVM
        {
            Codes = codes.Split(';', StringSplitOptions.RemoveEmptyEntries),
            JustEnabled = justEnabled,
            // A setup forced at sign-in goes on into the site; one started from the menu returns to its page.
            ContinueUrl = TempData["setupRequired"] is bool req && req ? Url.Content("~/") : Url.Action(nameof(Index))
        };
        // Right after setup the codes stay on the same full-screen design as the setup; new codes later are in the site.
        return View(justEnabled ? "SetupCodes" : "RecoveryCodes", model);
    }

    /// <summary>
    /// The codes go to the next page through TempData (encrypted, read once) rather than straight into a view:
    /// the sign-in was just refreshed, and only the next request carries it with the menu permissions.
    /// </summary>
    private IActionResult ShowCodes(System.Collections.Generic.IEnumerable<string> codes, bool justEnabled)
    {
        TempData["recoveryCodes"] = string.Join(";", codes);
        TempData["justEnabled"] = justEnabled;
        return RedirectToAction(nameof(Codes));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Disable(string password)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login", "Accounts");
        if (!user.TwoFactorEnabled) return RedirectToAction(nameof(Index));
        if (!TwoFactorRules.CanTurnOff(await _settings.GetAsync(), await _users.GetRolesAsync(user)))
        {
            TempData["error"] = L["Your school requires two-step sign-in for your role, so it cannot be turned off."].Value;
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrEmpty(password) || !await _users.CheckPasswordAsync(user, password))
        {
            TempData["error"] = L["The password is not correct."].Value;
            return RedirectToAction(nameof(Index));
        }

        await _users.SetTwoFactorEnabledAsync(user, false);
        await _users.ResetAuthenticatorKeyAsync(user); // the old app entry stops working
        await _signIn.ForgetTwoFactorClientAsync();
        await AfterChangeAsync(user, "turned off two-step sign-in");
        TempData["success"] = L["Two-step sign-in is turned off. You can remove the entry from your authenticator app."].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgetDevice()
    {
        await _signIn.ForgetTwoFactorClientAsync();
        TempData["success"] = L["This device will ask for a code at the next sign-in."].Value;
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------- second sign-in step

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Verify(string returnUrl, bool rememberMe = false, bool recovery = false)
    {
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null) return RedirectToAction("Login", "Accounts");
        var setting = await _settings.GetAsync();
        return View(new TwoFactorVerifyVM
        {
            ReturnUrl = returnUrl,
            RememberMe = rememberMe,
            UseRecoveryCode = recovery,
            AllowRememberDevice = setting.AllowRememberDevice
        });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    [SignInEndpoint]
    public async Task<IActionResult> Verify(TwoFactorVerifyVM model)
    {
        var user = await _signIn.GetTwoFactorAuthenticationUserAsync();
        if (user == null)
        {
            TempData["msg"] = L["The sign-in took too long. Please sign in again."].Value;
            return RedirectToAction("Login", "Accounts");
        }
        var setting = await _settings.GetAsync();
        model.AllowRememberDevice = setting.AllowRememberDevice;

        SignInResult result;
        if (model.UseRecoveryCode)
        {
            var code = TwoFactorRules.NormaliseRecoveryCode(model.Code);
            result = string.IsNullOrEmpty(code) ? SignInResult.Failed : await _signIn.TwoFactorRecoveryCodeSignInAsync(code);
        }
        else
        {
            var code = TwoFactorRules.NormaliseAppCode(model.Code);
            result = code.Length != 6
                ? SignInResult.Failed
                : await _signIn.TwoFactorAuthenticatorSignInAsync(code, model.RememberMe, model.RememberDevice && setting.AllowRememberDevice);
        }

        if (result.Succeeded)
        {
            _status.Invalidate(user.Id);
            await Log($"{user.UserName} signed in with two-step sign-in{(model.UseRecoveryCode ? " (recovery code)" : "")}.");
            if (model.UseRecoveryCode && await _users.CountRecoveryCodesAsync(user) <= 2)
            {
                TempData["warning"] = L["You have few recovery codes left. Make new ones on the Two-Step Sign-in page."].Value;
            }
            if (user.UserType == 's') return RedirectToAction("profile", "students", new { id = user.ReferenceId });
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl) && model.ReturnUrl != "/")
                return Redirect(model.ReturnUrl);
            return RedirectToAction("index", "home");
        }

        if (result.IsLockedOut)
        {
            await Log($"{user.UserName} is locked after wrong two-step sign-in codes.");
            TempData["msg"] = L["Too many wrong codes. This account is locked for a few minutes."].Value;
            return RedirectToAction("Login", "Accounts");
        }
        ModelState.AddModelError(string.Empty, model.UseRecoveryCode
            ? L["The recovery code is not correct, or it was used already."]
            : L["The code is not correct. Check the time on your phone and try the newest code."]);
        model.Code = null;
        return View(model);
    }

    // ---------------------------------------------------------------- helpers

    private async Task<TwoFactorSetupVM> SetupModelAsync(ApplicationUser user, bool required)
    {
        var key = await _users.GetAuthenticatorKeyAsync(user);
        var issuer = (await _institutes.GetAllAsync())?.FirstOrDefault()?.Name;
        if (string.IsNullOrWhiteSpace(issuer)) issuer = "SchoolBD";
        var uri = TwoFactorRules.OtpAuthUri(issuer, user.UserName, key);
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(6);
        return new TwoFactorSetupVM
        {
            SharedKey = TwoFactorRules.FormatKey(key),
            QrDataUri = "data:image/png;base64," + Convert.ToBase64String(png),
            Issuer = issuer,
            Account = user.UserName,
            OtpAuthUri = uri,
            Required = required
        };
    }

    private async Task AfterChangeAsync(ApplicationUser user, string what)
    {
        _status.Invalidate(user.Id);
        // Turning it on or off changes the security stamp (signing out other browsers and the mobile app);
        // this browser stays signed in.
        await _signIn.RefreshSignInAsync(user);
        await Log($"{user.UserName} {what}.");
    }

    private async Task Log(string message)
    {
        if (_log != null) await _log.InfoAsync(message);
    }
}
