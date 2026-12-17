using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS_App.ViewModels.Accounting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Finance › Accounts › Vouchers: list, new receipt / payment / journal / contra vouchers, view, print, edit and cancel.</summary>
public class VouchersController : AccountingControllerBase
{
    public VouchersController(IAccountingManager accounting, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<VouchersController> logger)
        : base(accounting, authorization, localizer, logger)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexVouchersPolicy")]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, VoucherType? type, VoucherSource? source, string search)
    {
        GlobalUI.PageTitle = "Vouchers";
        await SyncFeesAsync();
        var model = new VoucherIndexVM
        {
            From = from ?? new DateTime(Today.Year, Today.Month, 1),
            To = to ?? Today,
            Type = type,
            Source = source,
            Search = search,
            CanCreate = await CanAsync("CreateVouchersPolicy"),
            BooksStarted = (await Accounting.GetSettingsAsync())?.StartDate != null
        };
        model.Vouchers = await Accounting.SearchVouchersAsync(new VoucherFilter
        {
            From = model.From, To = model.To, Type = type, Source = source, Search = search
        });
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = "CreateVouchersPolicy")]
    public async Task<IActionResult> Create(VoucherType type = VoucherType.Payment)
    {
        GlobalUI.PageTitle = "New Voucher";
        var model = new VoucherFormVM { VoucherType = type, VoucherDate = Today };
        // Receipts start with a cash line on the debit side, payments on the credit side.
        var cash = (await Accounting.GetAccountsAsync()).FirstOrDefault(a => a.SystemKey == "CASH" && a.IsActive);
        model.Lines = type switch
        {
            VoucherType.Receipt => new() { new() { AccountHeadId = cash?.Id ?? 0 }, new() },
            VoucherType.Payment => new() { new(), new() { AccountHeadId = cash?.Id ?? 0 } },
            _ => new() { new(), new() }
        };
        return View("Form", await WithAccountsAsync(model));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateVouchersPolicy")]
    public async Task<IActionResult> Create(VoucherFormVM model)
    {
        var result = await Accounting.CreateVoucherAsync(ToInput(model), UserName);
        if (!result.Ok)
        {
            // Blank debit/credit boxes fail decimal binding ("The value '' is invalid"); the manager's
            // check is the one that matters, so show only its message.
            ModelState.Clear();
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
            GlobalUI.PageTitle = "New Voucher";
            return View("Form", await WithAccountsAsync(model));
        }
        Success("The voucher was saved.");
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    [HttpGet]
    [Authorize(Policy = "CreateVouchersPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var voucher = await Accounting.GetVoucherAsync(id);
        if (voucher == null) return NotFound();
        if (voucher.IsCancelled || voucher.Source != VoucherSource.Manual) return RedirectToAction(nameof(Details), new { id });

        GlobalUI.PageTitle = "Edit Voucher";
        return View("Form", await WithAccountsAsync(new VoucherFormVM
        {
            Id = voucher.Id,
            VoucherNo = voucher.VoucherNo,
            VoucherType = voucher.VoucherType,
            VoucherDate = voucher.VoucherDate,
            Narration = voucher.Narration,
            Reference = voucher.Reference,
            Lines = voucher.Lines.OrderBy(l => l.Id).Select(l => new VoucherLineInput
            {
                AccountHeadId = l.AccountHeadId, Debit = l.Debit, Credit = l.Credit, Note = l.Note
            }).ToList()
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateVouchersPolicy")]
    public async Task<IActionResult> Edit(int id, VoucherFormVM model)
    {
        var result = await Accounting.UpdateVoucherAsync(id, ToInput(model), UserName);
        if (!result.Ok)
        {
            // Blank debit/credit boxes fail decimal binding ("The value '' is invalid"); the manager's
            // check is the one that matters, so show only its message.
            ModelState.Clear();
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
            model.Id = id;
            GlobalUI.PageTitle = "Edit Voucher";
            return View("Form", await WithAccountsAsync(model));
        }
        Success("The voucher was saved.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = "IndexVouchersPolicy")]
    public async Task<IActionResult> Details(int id)
    {
        var voucher = await Accounting.GetVoucherAsync(id);
        if (voucher == null) return NotFound();
        GlobalUI.PageTitle = "Voucher " + voucher.VoucherNo;
        var manual = voucher.Source == VoucherSource.Manual && !voucher.IsCancelled;
        return View(new VoucherDetailsVM
        {
            Voucher = voucher,
            CanEdit = manual && await CanAsync("CreateVouchersPolicy"),
            CanCancel = manual && await CanAsync("CancelVouchersPolicy"),
            ExpenseId = voucher.Source == VoucherSource.Expense ? voucher.SourceId : null,
            InventoryDocumentId = voucher.Source is VoucherSource.InventoryPurchase or VoucherSource.InventorySupplierPayment ? voucher.SourceId : null
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CancelVouchersPolicy")]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        var result = await Accounting.CancelVoucherAsync(id, reason, UserName);
        if (result.Ok) Success("The voucher was cancelled. It stays in the list, but no longer counts in the books.");
        else Failure(result);
        return RedirectToAction(nameof(Details), new { id });
    }

    private static VoucherInput ToInput(VoucherFormVM model) => new()
    {
        VoucherType = model.VoucherType,
        VoucherDate = model.VoucherDate,
        Narration = model.Narration,
        Reference = model.Reference,
        Lines = model.Lines ?? new List<VoucherLineInput>()
    };

    private async Task<VoucherFormVM> WithAccountsAsync(VoucherFormVM model)
    {
        var used = (model.Lines ?? new()).Select(l => l.AccountHeadId).ToHashSet();
        // Active accounts, plus inactive ones already on the voucher so an edit still shows them.
        model.Accounts = (await Accounting.GetAccountsAsync()).Where(a => a.IsActive || used.Contains(a.Id)).ToList();
        if (model.Lines == null || model.Lines.Count == 0) model.Lines = new() { new(), new() };
        return model;
    }
}
