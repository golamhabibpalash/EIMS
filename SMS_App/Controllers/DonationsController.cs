using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS.Entities.Donations;
using SMS_App.Utilities.Others;
using SMS_App.ViewModels.Accounting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Finance › Donations: record gifts from donors (existing or new). Each donation gets a money-receipt
/// number and posts a Receipt voucher (debit the cash / bank it went into, credit the fund's income
/// account). Donations are never deleted, only cancelled together with their voucher.
/// </summary>
public class DonationsController : AccountingControllerBase
{
    private readonly IDonationManager _donations;
    private readonly IInstituteManager _institutes;

    public DonationsController(IAccountingManager accounting, IDonationManager donations, IInstituteManager institutes,
        IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer, ILogger<DonationsController> logger)
        : base(accounting, authorization, localizer, logger)
    {
        _donations = donations;
        _institutes = institutes;
    }

    [HttpGet]
    [Authorize(Policy = "IndexDonationsPolicy")]
    public async Task<IActionResult> Index(DateTime? from, DateTime? to, int? fundId, string search, int? donorId)
    {
        var model = await BuildIndexAsync(from, to, fundId, search, null);
        if (model.CanCreate)
        {
            model.Form = await WithListsAsync(new DonationFormVM
            {
                DonationDate = Today,
                DonorId = donorId,
                DonationFundId = model.Funds.Count(f => f.IsActive) == 1 ? model.Funds.First(f => f.IsActive).Id : null,
                ReceivedIntoAccountId = await DefaultCashAsync()
            });
        }
        return View(model);
    }

    private async Task<DonationIndexVM> BuildIndexAsync(DateTime? from, DateTime? to, int? fundId, string search, DonationFormVM form)
    {
        GlobalUI.PageTitle = "Donations";
        var model = new DonationIndexVM
        {
            From = (from ?? new DateTime(Today.Year, Today.Month, 1)).Date,
            To = (to ?? Today).Date,
            DonationFundId = fundId,
            Search = search,
            CanCreate = await CanAsync("CreateDonationsPolicy"),
            CanEdit = await CanAsync("EditDonationsPolicy"),
            CanCancel = await CanAsync("CancelDonationsPolicy")
        };
        if (model.From > model.To) (model.From, model.To) = (model.To, model.From);
        model.Donations = await _donations.SearchDonationsAsync(new DonationFilter
        {
            From = model.From, To = model.To, DonationFundId = fundId, Search = search
        });
        model.Funds = await _donations.GetFundsAsync();
        if (form != null && model.CanCreate) model.Form = await WithListsAsync(form);
        return model;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateDonationsPolicy")]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] DonationFormVM form)
    {
        form.Id = 0;
        var result = ModelState.IsValid
            ? await _donations.SaveDonationAsync(ToEntity(form), NewDonor(form), Today, UserName)
            : AccountingResult.Fail(FirstError());
        if (result.Ok)
        {
            Success("The donation was saved and posted to the books.");
            TempData["receiptId"] = result.Id;
            return RedirectToAction(nameof(Index));
        }
        // Show the form again with what was typed, and the reason.
        ViewData["FormError"] = L[result.Error ?? "Something went wrong."].Value;
        return View(nameof(Index), await BuildIndexAsync(null, null, null, null, form));
    }

    [HttpGet]
    [Authorize(Policy = "EditDonationsPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await _donations.GetDonationAsync(id);
        if (d == null) return NotFound();
        if (d.IsCancelled)
        {
            TempData["error"] = L["This donation is cancelled and cannot be changed."].Value;
            return RedirectToAction(nameof(Index));
        }
        GlobalUI.PageTitle = "Edit Donation";
        return View(await WithListsAsync(new DonationFormVM
        {
            Id = d.Id,
            DonationDate = d.DonationDate,
            DonorId = d.DonorId,
            DonationFundId = d.DonationFundId,
            Amount = d.Amount,
            Method = d.Method,
            ReceivedIntoAccountId = d.ReceivedIntoAccountId,
            ReferenceNo = d.ReferenceNo,
            Note = d.Note,
            ReceiptNo = d.ReceiptNo,
            VoucherId = d.VoucherId,
            VoucherNo = d.Voucher?.VoucherNo
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "EditDonationsPolicy")]
    public async Task<IActionResult> Edit(int id, DonationFormVM form)
    {
        form.Id = id;
        form.IsNewDonor = false;
        if (ModelState.IsValid)
        {
            var result = await _donations.SaveDonationAsync(ToEntity(form), null, Today, UserName);
            if (result.Ok)
            {
                Success("The donation was saved and posted to the books.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
        }
        GlobalUI.PageTitle = "Edit Donation";
        var saved = await _donations.GetDonationAsync(id);
        form.ReceiptNo = saved?.ReceiptNo;
        form.VoucherId = saved?.VoucherId;
        form.VoucherNo = saved?.Voucher?.VoucherNo;
        return View(await WithListsAsync(form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CancelDonationsPolicy")]
    public async Task<IActionResult> Cancel(int id, string reason, string returnUrl = null)
    {
        var result = await _donations.CancelDonationAsync(id, reason, UserName);
        if (result.Ok) Success("The donation was cancelled. Its voucher is kept as cancelled.");
        else Failure(result);
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    /// <summary>The money receipt to print and hand to the donor.</summary>
    [HttpGet]
    [Authorize(Policy = "IndexDonationsPolicy")]
    public async Task<IActionResult> Receipt(int id)
    {
        var d = await _donations.GetDonationAsync(id);
        if (d == null) return NotFound();
        GlobalUI.PageTitle = "Donation Receipt";
        var institute = (await _institutes.GetAllAsync()).FirstOrDefault();
        return View(new DonationReceiptVM
        {
            Donation = d,
            Institute = institute,
            InstituteName = SMS_App.Localization.InstituteDisplayName.For(institute) ?? "",
            AmountInWords = NumberToWords.ConvertAmount((double)d.Amount)
        });
    }

    private static Donation ToEntity(DonationFormVM form) => new()
    {
        Id = form.Id,
        DonationDate = form.DonationDate,
        DonorId = form.DonorId ?? 0,
        DonationFundId = form.DonationFundId ?? 0,
        Amount = form.Amount,
        Method = form.Method,
        ReceivedIntoAccountId = form.ReceivedIntoAccountId,
        ReferenceNo = form.ReferenceNo,
        Note = form.Note
    };

    private static Donor NewDonor(DonationFormVM form) => !form.IsNewDonor ? null : new Donor
    {
        Name = form.NewDonorName,
        Phone = form.NewDonorPhone,
        Address = form.NewDonorAddress,
        DonorType = form.NewDonorType,
        DonorSince = form.DonationDate
    };

    private string FirstError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m))
        ?? "Check the donation details.";

    private async Task<int> DefaultCashAsync() =>
        (await Accounting.GetAccountsAsync()).FirstOrDefault(a => a.SystemKey == "CASH" && a.IsActive)?.Id ?? 0;

    private async Task<DonationFormVM> WithListsAsync(DonationFormVM form)
    {
        form.Donors = (await _donations.GetDonorsAsync()).Where(d => d.IsActive || d.Id == form.DonorId).ToList();
        if (form.Id == 0 && !form.Donors.Any()) form.IsNewDonor = true;
        form.Funds = (await _donations.GetFundsAsync()).Where(f => f.IsActive || f.Id == form.DonationFundId).ToList();
        var cash = (await Accounting.GetAccountsAsync()).Where(a => a.IsCashOrBank && (a.IsActive || a.Id == form.ReceivedIntoAccountId));
        form.ReceivedIntoAccounts = new SelectList(cash, "Id", "Name", form.ReceivedIntoAccountId);
        return form;
    }
}
