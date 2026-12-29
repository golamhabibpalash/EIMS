using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS.Entities.Donations;
using SMS_App.ViewModels.Accounting;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Finance › Donations › Donation Setup: the funds / purposes a donation can be given for (General,
/// Zakat, Building …), each booked to an income account. Leave the account empty and an income account
/// of the same name is created in the chart of accounts.
/// </summary>
[Authorize(Policy = "ManageDonationFundsPolicy")]
public class DonationFundsController : AccountingControllerBase
{
    private readonly IDonationManager _donations;

    public DonationFundsController(IAccountingManager accounting, IDonationManager donations, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<DonationFundsController> logger)
        : base(accounting, authorization, localizer, logger)
    {
        _donations = donations;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? edit)
    {
        GlobalUI.PageTitle = "Donation Setup";
        var form = new DonationFundFormVM();
        if (edit.HasValue)
        {
            var fund = (await _donations.GetFundsAsync()).FirstOrDefault(f => f.Id == edit.Value);
            if (fund != null)
            {
                form = new DonationFundFormVM
                {
                    Id = fund.Id, Name = fund.Name, Description = fund.Description,
                    AccountHeadId = fund.AccountHeadId, IsActive = fund.IsActive
                };
            }
        }
        return View(await BuildAsync(form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([Bind(Prefix = "Form")] DonationFundFormVM form)
    {
        if (form.Id == 0) form.IsActive = true;
        if (ModelState.IsValid)
        {
            var result = await _donations.SaveFundAsync(new DonationFund
            {
                Id = form.Id,
                Name = form.Name,
                Description = form.Description,
                AccountHeadId = form.AccountHeadId,
                IsActive = form.IsActive
            }, UserName);
            if (result.Ok)
            {
                Success("The fund was saved.");
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
        }
        GlobalUI.PageTitle = "Donation Setup";
        return View(nameof(Index), await BuildAsync(form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _donations.DeleteFundAsync(id);
        if (result.Ok) Success("The fund was deleted.");
        else Failure(result);
        return RedirectToAction(nameof(Index));
    }

    private async Task<DonationFundIndexVM> BuildAsync(DonationFundFormVM form) => new()
    {
        Funds = await _donations.GetFundsAsync(),
        Form = form,
        IncomeAccounts = new SelectList((await Accounting.GetAccountsAsync())
                .Where(a => a.AccountType == AccountType.Income && (a.IsActive || a.Id == form.AccountHeadId))
                .Select(a => new { a.Id, Text = $"{a.Code} - {a.Name}" }),
            "Id", "Text", form.AccountHeadId)
    };
}
