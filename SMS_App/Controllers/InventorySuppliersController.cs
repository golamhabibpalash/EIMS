using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Inventory;
using SMS_App.ViewModels.Inventory;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Inventory › Suppliers: who the school buys from, what it owes them, and their statement.</summary>
[Authorize(Policy = "PurchaseInventoryPolicy")]
public class InventorySuppliersController : InventoryControllerBase
{
    public InventorySuppliersController(IInventoryManager inventory, IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Index(string search, bool showInactive = false)
    {
        GlobalUI.PageTitle = "Suppliers";
        var rows = (await Inventory.GetSupplierRowsAsync()).AsEnumerable();
        if (!showInactive) rows = rows.Where(r => r.Supplier.IsActive || r.Due != 0);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(r => r.Supplier.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                                || (r.Supplier.Phone ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)
                                || (r.Supplier.ContactPerson ?? "").Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return View(new InventorySupplierIndexVM
        {
            Rows = rows.OrderBy(r => r.Supplier.Name).ToList(),
            Search = search,
            ShowInactive = showInactive,
            PurchasesEnabled = (await Inventory.GetSettingsAsync()).EnablePurchases
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var row = await Inventory.GetSupplierRowAsync(id);
        if (row == null) return NotFound();
        GlobalUI.PageTitle = row.Supplier.Name;
        var entries = await Inventory.SearchDocumentsAsync(new InventoryDocumentFilter { SupplierId = id, Take = 1000 });
        return View(new InventorySupplierDetailsVM
        {
            Row = row,
            Entries = entries.OrderBy(e => e.DocDate).ThenBy(e => e.Id).ToList(),
            PurchasesEnabled = (await Inventory.GetSettingsAsync()).EnablePurchases
        });
    }

    [HttpGet]
    public IActionResult Create()
    {
        GlobalUI.PageTitle = "New Supplier";
        return View("Form", new InventorySupplierFormVM());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InventorySupplierFormVM form)
    {
        form.Id = 0;
        return await SaveAsync(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var row = await Inventory.GetSupplierRowAsync(id);
        if (row == null) return NotFound();
        var s = row.Supplier;
        GlobalUI.PageTitle = "Edit Supplier";
        return View("Form", new InventorySupplierFormVM
        {
            Id = s.Id, Name = s.Name, ContactPerson = s.ContactPerson, Phone = s.Phone,
            Email = s.Email, Address = s.Address, OpeningDue = s.OpeningDue, IsActive = s.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InventorySupplierFormVM form)
    {
        form.Id = id;
        return await SaveAsync(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        Report(await Inventory.DeleteSupplierAsync(id), "The supplier was deleted.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(InventorySupplierFormVM form)
    {
        if (ModelState.IsValid)
        {
            var result = await Inventory.SaveSupplierAsync(new InventorySupplier
            {
                Id = form.Id, Name = form.Name, ContactPerson = form.ContactPerson, Phone = form.Phone,
                Email = form.Email, Address = form.Address, OpeningDue = form.OpeningDue ?? 0, IsActive = form.IsActive
            }, UserName);
            if (result.Ok)
            {
                Success("The supplier was saved.");
                return RedirectToAction(nameof(Details), new { id = result.Id });
            }
            ModelState.AddModelError(string.Empty, Text(result));
        }
        GlobalUI.PageTitle = form.Id == 0 ? "New Supplier" : "Edit Supplier";
        return View("Form", form);
    }
}
