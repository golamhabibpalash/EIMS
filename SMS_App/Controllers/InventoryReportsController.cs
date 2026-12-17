using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS_App.ViewModels.Inventory;
using System;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Inventory › Reports: what was written off (damage &amp; wastage) and what was issued to whom.</summary>
[Authorize(Policy = "IndexInventoryPolicy")]
public class InventoryReportsController : InventoryControllerBase
{
    public InventoryReportsController(IInventoryManager inventory, IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Damage(DateTime? from, DateTime? to, int? storeId)
    {
        GlobalUI.PageTitle = "Damage Report";
        var (start, end) = Period(from, to);
        return View(new InventoryDamageReportVM
        {
            From = start,
            To = end,
            StoreId = storeId,
            Stores = await StoreListAsync(storeId, activeOnly: false),
            Rows = await Inventory.GetDamageReportAsync(start, end, storeId)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Issues(DateTime? from, DateTime? to, int? employeeId)
    {
        GlobalUI.PageTitle = "Issue Report";
        var (start, end) = Period(from, to);
        return View(new InventoryIssueReportVM
        {
            From = start,
            To = end,
            EmployeeId = employeeId,
            Employees = new SelectList(await Inventory.GetEmployeeNamesAsync(all: true), "Key", "Value", employeeId),
            Rows = await Inventory.GetIssueReportAsync(start, end, employeeId)
        });
    }

    /// <summary>The month so far by default; a reversed range is swapped.</summary>
    private static (DateTime From, DateTime To) Period(DateTime? from, DateTime? to)
    {
        var start = (from ?? new DateTime(Today.Year, Today.Month, 1)).Date;
        var end = (to ?? Today).Date;
        return end < start ? (end, start) : (start, end);
    }
}
