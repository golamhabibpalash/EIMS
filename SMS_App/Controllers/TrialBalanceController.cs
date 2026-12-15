using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS_App.ViewModels.Accounting;
using System;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Finance › Accounts › Trial Balance: every account's balance on a date; debits must equal credits.</summary>
public class TrialBalanceController : AccountingControllerBase
{
    public TrialBalanceController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<TrialBalanceController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexTrialBalancePolicy")]
    public async Task<IActionResult> Index(DateTime? asOf, bool includeZero = false)
    {
        GlobalUI.PageTitle = "Trial Balance";
        await SyncFeesAsync();
        var date = (asOf ?? Today).Date;
        return View(new TrialBalanceVM
        {
            AsOf = date,
            IncludeZero = includeZero,
            Report = await Accounting.GetTrialBalanceAsync(date, includeZero)
        });
    }
}
