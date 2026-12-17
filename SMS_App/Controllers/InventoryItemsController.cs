using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Inventory;
using SMS_App.ViewModels.Inventory;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Inventory › Items: the catalogue of things the school keeps in stock, with what is on hand.</summary>
public class InventoryItemsController : InventoryControllerBase
{
    public InventoryItemsController(IInventoryManager inventory, IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
    }

    [HttpGet]
    [Authorize(Policy = "IndexInventoryPolicy")]
    public async Task<IActionResult> Index(string search, int? categoryId, string status = "active")
    {
        GlobalUI.PageTitle = "Items";
        var items = await Inventory.GetItemsAsync();
        var stock = (await Inventory.GetStockAsync()).ToDictionary(r => r.ItemId);

        var filtered = items.AsEnumerable();
        if (status == "active") filtered = filtered.Where(i => i.IsActive);
        else if (status == "inactive") filtered = filtered.Where(i => !i.IsActive);
        if (categoryId.HasValue) filtered = filtered.Where(i => i.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(i => i.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                                        || i.Code.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var list = filtered.ToList();
        return View(new InventoryItemIndexVM
        {
            Items = list.Select(i => stock.TryGetValue(i.Id, out var row) ? row : new InventoryStockRow
            {
                ItemId = i.Id, ItemCode = i.Code, ItemName = i.Name, CategoryName = i.Category?.Name,
                UnitName = i.Unit?.Name, ReorderLevel = i.ReorderLevel, ItemIsActive = i.IsActive
            }).OrderBy(r => r.CategoryName).ThenBy(r => r.ItemName).ToList(),
            Details = list.ToDictionary(i => i.Id),
            Search = search,
            CategoryId = categoryId,
            Status = status,
            Categories = new SelectList(await Inventory.GetCategoriesAsync(), "Id", "Name", categoryId),
            CanManage = await CanAsync("SetupInventoryPolicy")
        });
    }

    [HttpGet]
    [Authorize(Policy = "SetupInventoryPolicy")]
    public async Task<IActionResult> Create()
    {
        GlobalUI.PageTitle = "New Item";
        return View("Form", await WithListsAsync(new InventoryItemFormVM()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "SetupInventoryPolicy")]
    public async Task<IActionResult> Create(InventoryItemFormVM form, string next)
    {
        form.Id = 0;
        return await SaveAsync(form, next);
    }

    [HttpGet]
    [Authorize(Policy = "SetupInventoryPolicy")]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await Inventory.GetItemAsync(id);
        if (item == null) return NotFound();
        GlobalUI.PageTitle = "Edit Item";
        return View("Form", await WithListsAsync(new InventoryItemFormVM
        {
            Id = item.Id,
            Code = item.Code,
            Name = item.Name,
            CategoryId = item.CategoryId,
            UnitId = item.UnitId,
            ReorderLevel = item.ReorderLevel,
            Description = item.Description,
            IsActive = item.IsActive,
            OnHand = (await Inventory.GetStockAsync()).FirstOrDefault(r => r.ItemId == id)?.Quantity ?? 0
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "SetupInventoryPolicy")]
    public async Task<IActionResult> Edit(int id, InventoryItemFormVM form)
    {
        form.Id = id;
        return await SaveAsync(form, null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "SetupInventoryPolicy")]
    public async Task<IActionResult> Delete(int id)
    {
        Report(await Inventory.DeleteItemAsync(id), "The item was deleted.");
        return RedirectToAction(nameof(Index));
    }

    /// <param name="next">"new": save and open an empty form for the next item.</param>
    private async Task<IActionResult> SaveAsync(InventoryItemFormVM form, string next)
    {
        if (ModelState.IsValid)
        {
            var result = await Inventory.SaveItemAsync(new InventoryItem
            {
                Id = form.Id,
                Code = form.Code,
                Name = form.Name,
                CategoryId = form.CategoryId,
                UnitId = form.UnitId,
                ReorderLevel = form.ReorderLevel ?? 0,
                Description = form.Description,
                IsActive = form.IsActive
            }, UserName);
            if (result.Ok)
            {
                Success("The item was saved.");
                return next == "new" ? RedirectToAction(nameof(Create)) : RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, Text(result));
        }
        GlobalUI.PageTitle = form.Id == 0 ? "New Item" : "Edit Item";
        return View("Form", await WithListsAsync(form));
    }

    private async Task<InventoryItemFormVM> WithListsAsync(InventoryItemFormVM form)
    {
        var categories = (await Inventory.GetCategoriesAsync()).Where(c => c.IsActive || c.Id == form.CategoryId);
        var units = (await Inventory.GetUnitsAsync()).Where(u => u.IsActive || u.Id == form.UnitId);
        form.Categories = new SelectList(categories, "Id", "Name", form.CategoryId);
        form.Units = new SelectList(units, "Id", "Name", form.UnitId);
        return form;
    }
}
