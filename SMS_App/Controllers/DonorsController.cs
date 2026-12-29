using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Donations;
using SMS_App.ViewModels.Accounting;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Finance › Donations › Donors: the people and organizations who give to the institute, with what each
/// has given (recorded donations plus, for an existing donor, what was given before the software was used).
/// </summary>
public class DonorsController : AccountingControllerBase
{
    private readonly IDonationManager _donations;

    public DonorsController(IAccountingManager accounting, IDonationManager donations, IAuthorizationService authorization,
        IStringLocalizer<SharedResource> localizer, ILogger<DonorsController> logger)
        : base(accounting, authorization, localizer, logger)
    {
        _donations = donations;
    }

    [HttpGet]
    [Authorize(Policy = "IndexDonorsPolicy")]
    public async Task<IActionResult> Index(string search, bool includeInactive = false)
    {
        GlobalUI.PageTitle = "Donors";
        return View(new DonorIndexVM
        {
            Search = search,
            IncludeInactive = includeInactive,
            Donors = await _donations.SearchDonorsAsync(new DonorFilter { Search = search, IncludeInactive = includeInactive }),
            CanManage = await CanAsync("ManageDonorsPolicy"),
            CanRecord = await CanAsync("CreateDonationsPolicy")
        });
    }

    [HttpGet]
    [Authorize(Policy = "IndexDonorsPolicy")]
    public async Task<IActionResult> Details(int id)
    {
        var donor = await _donations.GetDonorAsync(id);
        if (donor == null) return NotFound();
        GlobalUI.PageTitle = "Donor";
        var donations = await _donations.SearchDonationsAsync(new DonationFilter { DonorId = id, Take = 5000 });
        return View(new DonorDetailsVM
        {
            Donor = donor,
            Donations = donations,
            RecordedTotal = donations.Where(d => !d.IsCancelled).Sum(d => d.Amount),
            CanManage = await CanAsync("ManageDonorsPolicy"),
            CanRecord = await CanAsync("CreateDonationsPolicy")
        });
    }

    [HttpGet]
    [Authorize(Policy = "ManageDonorsPolicy")]
    public IActionResult Create()
    {
        GlobalUI.PageTitle = "Add Donor";
        return View("Edit", new DonorFormVM { DonorSince = Today });
    }

    [HttpGet]
    [Authorize(Policy = "ManageDonorsPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await _donations.GetDonorAsync(id);
        if (d == null) return NotFound();
        GlobalUI.PageTitle = "Edit Donor";
        return View(new DonorFormVM
        {
            Id = d.Id,
            Code = d.Code,
            Name = d.Name,
            NameBangla = d.NameBangla,
            DonorType = d.DonorType,
            ContactPerson = d.ContactPerson,
            Phone = d.Phone,
            Email = d.Email,
            Address = d.Address,
            DonorSince = d.DonorSince,
            PriorDonations = d.PriorDonations,
            Note = d.Note,
            IsActive = d.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageDonorsPolicy")]
    public async Task<IActionResult> Save(DonorFormVM form)
    {
        if (ModelState.IsValid)
        {
            var result = await _donations.SaveDonorAsync(new Donor
            {
                Id = form.Id,
                Name = form.Name,
                NameBangla = form.NameBangla,
                DonorType = form.DonorType,
                ContactPerson = form.ContactPerson,
                Phone = form.Phone,
                Email = form.Email,
                Address = form.Address,
                DonorSince = form.DonorSince,
                PriorDonations = form.PriorDonations,
                Note = form.Note,
                IsActive = form.Id == 0 || form.IsActive
            }, Today, UserName);
            if (result.Ok)
            {
                Success("The donor was saved.");
                return RedirectToAction(nameof(Details), new { id = result.Id });
            }
            ModelState.AddModelError(string.Empty, L[result.Error].Value);
        }
        GlobalUI.PageTitle = form.Id == 0 ? "Add Donor" : "Edit Donor";
        if (form.Id != 0) form.Code = (await _donations.GetDonorAsync(form.Id))?.Code;
        return View("Edit", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageDonorsPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _donations.DeleteDonorAsync(id);
        if (result.Ok)
        {
            Success("The donor was deleted.");
            return RedirectToAction(nameof(Index));
        }
        Failure(result);
        return RedirectToAction(nameof(Details), new { id });
    }
}
