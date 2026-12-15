using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS_App.ViewModels.Accounting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Finance › Accounts › Chart: the chart of accounts, opening balances and the accounts settings.</summary>
public class AccountHeadsController : AccountingControllerBase
{
    public AccountHeadsController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<AccountHeadsController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexAccountHeadsPolicy")]
    public async Task<IActionResult> Index()
    {
        GlobalUI.PageTitle = "Chart of Accounts";
        await SyncFeesAsync();
        var accounts = await Accounting.GetAccountsAsync();
        var settings = await Accounting.GetSettingsAsync();
        return View(new ChartVM
        {
            Accounts = accounts,
            Balances = await Accounting.GetBalancesAsync(Today),
            Settings = settings,
            FeeCashName = accounts.FirstOrDefault(a => a.Id == settings?.FeeCashAccountId)?.Name,
            FeeIncomeName = accounts.FirstOrDefault(a => a.Id == settings?.FeeIncomeAccountId)?.Name,
            CanManage = await CanAsync("ManageAccountHeadsPolicy"),
            Today = Today
        });
    }

    [HttpGet]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Create(AccountType type = AccountType.Expense)
    {
        GlobalUI.PageTitle = "New Account";
        return View("Form", new AccountFormVM { AccountType = type, Code = await Accounting.SuggestAccountCodeAsync(type) });
    }

    /// <summary>The next free code for a type, for the form's code box when the type changes.</summary>
    [HttpGet]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> SuggestCode(AccountType type) => Json(await Accounting.SuggestAccountCodeAsync(type));

    [HttpGet]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var account = await Accounting.GetAccountAsync(id);
        if (account == null) return NotFound();
        GlobalUI.PageTitle = "Edit Account";
        return View("Form", new AccountFormVM
        {
            Id = account.Id,
            Code = account.Code,
            Name = account.Name,
            AccountType = account.AccountType,
            IsCashOrBank = account.IsCashOrBank,
            IsActive = account.IsActive,
            Description = account.Description,
            OpeningBalance = account.OpeningBalance,
            IsSystem = !string.IsNullOrEmpty(account.SystemKey)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Save(AccountFormVM model)
    {
        if (!ModelState.IsValid)
        {
            GlobalUI.PageTitle = model.Id == 0 ? "New Account" : "Edit Account";
            return View("Form", model);
        }

        var result = await Accounting.SaveAccountAsync(new AccountHead
        {
            Id = model.Id,
            Code = model.Code,
            Name = model.Name,
            AccountType = model.AccountType,
            IsCashOrBank = model.IsCashOrBank,
            IsActive = model.Id == 0 || model.IsActive,
            Description = model.Description,
            OpeningBalance = model.OpeningBalance
        }, UserName);

        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
            GlobalUI.PageTitle = model.Id == 0 ? "New Account" : "Edit Account";
            return View("Form", model);
        }
        Success(model.Id == 0 ? "The account was added." : "The account was saved.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Accounting.DeleteAccountAsync(id);
        if (result.Ok) Success("The account was deleted.");
        else Failure(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Settings()
    {
        GlobalUI.PageTitle = "Accounts Settings";
        var settings = await Accounting.GetSettingsAsync();
        return View(await BuildSettingsAsync(new AccountingSettingsVM
        {
            StartDate = settings?.StartDate,
            FeeCashAccountId = settings?.FeeCashAccountId,
            FeeIncomeAccountId = settings?.FeeIncomeAccountId
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAccountHeadsPolicy")]
    public async Task<IActionResult> Settings(AccountingSettingsVM model)
    {
        var result = await Accounting.SaveSettingsAsync(model.StartDate, model.FeeCashAccountId, model.FeeIncomeAccountId, UserName);
        if (!result.Ok)
        {
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
            GlobalUI.PageTitle = "Accounts Settings";
            return View(await BuildSettingsAsync(model));
        }

        if (model.StartDate.HasValue)
        {
            try
            {
                var sync = await Accounting.SyncFeeCollectionsAsync(UserName);
                TempData["success"] = string.Format(L["Settings saved. {0} fee collection(s) were posted to the books."].Value, sync.Posted);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Posting fee collections after saving the accounts settings failed.");
                TempData["error"] = L["Settings saved, but posting fee collections failed. Open Vouchers to try again."].Value;
            }
        }
        else
        {
            Success("Settings saved. Fee collections are not posted to the books until a start date is set.");
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<AccountingSettingsVM> BuildSettingsAsync(AccountingSettingsVM model)
    {
        var accounts = (await Accounting.GetAccountsAsync()).Where(a => a.IsActive).ToList();
        model.CashAccounts = new SelectList(accounts.Where(a => a.IsCashOrBank), "Id", "Name", model.FeeCashAccountId);
        model.IncomeAccounts = new SelectList(accounts.Where(a => a.AccountType == AccountType.Income), "Id", "Name", model.FeeIncomeAccountId);
        return model;
    }
}
