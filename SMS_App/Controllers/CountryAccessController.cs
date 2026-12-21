using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.GeoRestriction;
using SMS.BLL.MultiTenancy;
using SMS.Entities.Security;
using SMS_App.Utilities.GeoRestriction;
using SMS_App.ViewModels.GeoRestriction;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Admin › Security Setup › Country Access: which countries may use the school's website and app,
/// how many sign-in attempts an address abroad may make, and the always-allowed addresses. The check
/// itself is <see cref="GeoRestrictionMiddleware"/>; this page edits the settings, shows the admin's
/// own connection, tests an address, keeps the country database current and lists refused requests.
/// </summary>
[Authorize(Policy = "ManageCountryAccessPolicy")]
public class CountryAccessController : Controller
{
    private readonly IGeoRestrictionManager _manager;
    private readonly GeoRestrictionSettingsCache _cache;
    private readonly GeoIpDatabase _database;
    private readonly GeoBlockLog _log;
    private readonly ITenantContext _tenant;
    private readonly IConfiguration _config;
    private readonly IStringLocalizer<SharedResource> L;

    public CountryAccessController(IGeoRestrictionManager manager, GeoRestrictionSettingsCache cache, GeoIpDatabase database,
        GeoBlockLog log, ITenantContext tenant, IConfiguration config, IStringLocalizer<SharedResource> localizer)
    {
        _manager = manager;
        _cache = cache;
        _database = database;
        _log = log;
        _tenant = tenant;
        _config = config;
        L = localizer;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string testIp)
    {
        GlobalUI.PageTitle = "Country Access";
        var setting = await _manager.GetSettingAsync();
        var model = new CountryAccessVM
        {
            Setting = setting,
            Countries = GeoCountries.All,
            SuggestedAbroad = GeoCountries.SuggestedAbroad,
            DatabaseLoaded = _database.IsLoaded,
            DatabaseBuilt = _database.BuildDate,
            DatabaseChecked = _database.LastChecked,
            DatabaseError = _database.LastError,
            ForceOff = _config.GetValue("GeoRestriction:ForceOff", false),
            You = Check(setting, ClientIpResolver.Resolve(HttpContext)),
            Recent = _log.Recent(_tenant.Scoped("geo")).Take(50).ToList(),
            BlockedTotal = _log.Total(_tenant.Scoped("geo")),
            HomeSignInLimit = GeoRestrictionRules.HomeSignInLimit,
            AbroadWindowMinutes = GeoRestrictionRules.AbroadSignInWindowMinutes,
            TestIp = testIp?.Trim()
        };
        if (!string.IsNullOrWhiteSpace(testIp))
        {
            if (IPAddress.TryParse(testIp.Trim(), out var address)) model.Test = Check(setting, address);
            else model.TestError = L["Enter a valid IP address, such as 103.4.145.10."];
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CountryAccessFormVM form)
    {
        var input = (form ?? new CountryAccessFormVM()).ToSetting();
        var check = _manager.Validate(input);
        if (!check.Ok)
        {
            TempData["error"] = Text(check);
            return RedirectToAction(nameof(Index));
        }

        // Never let an administrator lock themselves out with one click.
        var you = input.IsEnabled ? Check(input, ClientIpResolver.Resolve(HttpContext)) : null;
        if (you != null && (you.PageVerdict.IsBlocked || you.SignInVerdict.IsBlocked))
        {
            TempData["error"] = string.Format(L["These settings would block your own connection ({0}, {1}). Add your country, or your IP address to the always-allowed list, first."].Value,
                you.Ip ?? "?", you.CountryName ?? L["unknown location"].Value);
            return RedirectToAction(nameof(Index));
        }

        var result = await _manager.SaveAsync(input, User.Identity?.Name);
        if (!result.Ok)
        {
            TempData["error"] = Text(result);
            return RedirectToAction(nameof(Index));
        }
        _cache.Invalidate();
        TempData["success"] = input.IsEnabled
            ? L["Saved. Country access is now checked on every visit."].Value
            : L["Saved. Country access is switched off: everyone can visit."].Value;
        if (input.IsEnabled && !_database.IsLoaded)
            TempData["warning"] = L["The country database is not loaded yet, so nobody is refused until it is. Use Update now below."].Value;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Downloads the latest country database now (normally done automatically each month).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDatabase(CancellationToken cancel)
    {
        var ok = await _database.UpdateAsync(force: true, GeoDatabaseUpdater.MaxAgeDays, cancel);
        if (ok && _database.LastError == null)
            TempData["success"] = string.Format(L["The country database is up to date (built {0})."].Value,
                _database.BuildDate?.ToString("dd MMM yyyy") ?? "?");
        else
            TempData["error"] = L["The country database could not be downloaded. The server may not reach the internet; it will try again tomorrow."].Value;
        return RedirectToAction(nameof(Index));
    }

    private CountryAccessCheckVM Check(GeoRestrictionSetting setting, IPAddress address)
    {
        var code = address == null || GeoRestrictionRules.IsPrivate(address) ? null : _database.Lookup(address);
        // The check as it would be with the country check switched on, so the page shows what would happen.
        var asOn = new GeoRestrictionSetting
        {
            IsEnabled = true,
            HomeCountries = setting.HomeCountries,
            AbroadCountries = setting.AbroadCountries,
            OtherCountriesMode = setting.OtherCountriesMode,
            AbroadSignInLimit = setting.AbroadSignInLimit,
            AllowUnknown = setting.AllowUnknown,
            AllowedIps = setting.AllowedIps
        };
        return new CountryAccessCheckVM
        {
            Ip = address?.ToString(),
            CountryCode = code,
            CountryName = code == null ? null : GeoCountries.NameOf(code),
            PageVerdict = GeoRestrictionRules.Decide(asOn, address, code, _database.IsLoaded, isSignIn: false),
            SignInVerdict = GeoRestrictionRules.Decide(asOn, address, code, _database.IsLoaded, isSignIn: true)
        };
    }

    private string Text(GeoRestrictionResult result)
    {
        var template = L[result.Error ?? "Something went wrong."].Value;
        return result.ErrorArgs.Length == 0 ? template : string.Format(template, result.ErrorArgs);
    }
}
