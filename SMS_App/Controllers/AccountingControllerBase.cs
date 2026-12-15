using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS_App.Utilities.Institutes;
using System;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>What the Finance › Accounts / Expenses screens share: the manager, today's date, permission checks, messages.</summary>
[Authorize]
public abstract class AccountingControllerBase : Controller
{
    protected readonly IAccountingManager Accounting;
    protected readonly IAuthorizationService Authorization;
    protected readonly IStringLocalizer<SharedResource> L;
    protected readonly ILogger Logger;

    protected AccountingControllerBase(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger logger)
    {
        Accounting = accounting;
        Authorization = authorization;
        L = localizer;
        Logger = logger;
    }

    protected string UserName => User?.Identity?.Name ?? "";

    /// <summary>Today in the institute's time zone (the Linux servers run on UTC).</summary>
    protected static DateTime Today => InstituteClock.Now().Date;

    protected async Task<bool> CanAsync(string policy) => (await Authorization.AuthorizeAsync(User, policy)).Succeeded;

    protected void Success(string english) => TempData["success"] = L[english].Value;

    protected void Failure(AccountingResult result) => TempData["error"] = L[result.Error ?? "Something went wrong."].Value;

    /// <summary>
    /// Brings fee collections into the books before a report is shown. Best-effort: a failure is logged
    /// and the page still opens (it may then miss the latest payments until the next visit).
    /// </summary>
    protected async Task SyncFeesAsync()
    {
        try
        {
            await Accounting.SyncFeeCollectionsAsync(UserName);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Syncing fee collections into the accounts failed.");
        }
    }
}
