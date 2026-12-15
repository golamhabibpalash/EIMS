using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS_App.ViewModels.Accounting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Finance › Accounts › Ledger: one account's entries for a period with opening, running and closing balance.</summary>
public class LedgerController : AccountingControllerBase
{
    public LedgerController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<LedgerController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexLedgerPolicy")]
    public async Task<IActionResult> Index(int? accountId, DateTime? from, DateTime? to)
    {
        GlobalUI.PageTitle = "Ledger";
        await SyncFeesAsync();
        var accounts = await Accounting.GetAccountsAsync();
        // Cash in Hand is the ledger people open most; start there.
        accountId ??= accounts.FirstOrDefault(a => a.SystemKey == "CASH")?.Id ?? accounts.FirstOrDefault()?.Id;

        var model = new LedgerVM
        {
            AccountId = accountId,
            From = (from ?? new DateTime(Today.Year, Today.Month, 1)).Date,
            To = (to ?? Today).Date,
            Accounts = accounts
        };
        if (accountId.HasValue)
            model.Report = await Accounting.GetLedgerAsync(accountId.Value, model.From, model.To);
        if (model.Report != null)
        {
            model.From = model.Report.From;
            model.To = model.Report.To;
        }
        return View(model);
    }
}
