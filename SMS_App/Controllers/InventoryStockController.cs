using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS_App.ViewModels.Inventory;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>Inventory › Stock on Hand and the item ledger (every movement with a running balance).</summary>
[Authorize(Policy = "IndexInventoryPolicy")]
public class InventoryStockController : InventoryControllerBase
{
    public InventoryStockController(IInventoryManager inventory, IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? storeId, int? categoryId, bool low = false)
    {
        GlobalUI.PageTitle = "Stock on Hand";
        var settings = await Inventory.GetSettingsAsync();
        return View(new InventoryStockVM
        {
            Rows = await Inventory.GetStockAsync(storeId, categoryId, low),
            StoreId = storeId,
            CategoryId = categoryId,
            LowOnly = low,
            Stores = await StoreListAsync(storeId, activeOnly: false),
            Categories = new SelectList(await Inventory.GetCategoriesAsync(), "Id", "Name", categoryId),
            PendingDamage = settings.EnableDamage ? await Inventory.CountPendingDamageAsync() : 0
        });
    }

    [HttpGet]
    public async Task<IActionResult> Ledger(int? itemId, int? storeId, DateTime? from, DateTime? to)
    {
        GlobalUI.PageTitle = "Item Ledger";
        var items = await Inventory.GetItemsAsync();
        var model = new InventoryLedgerVM
        {
            ItemId = itemId,
            StoreId = storeId,
            From = (from ?? new DateTime(Today.Year, 1, 1)).Date,
            To = (to ?? Today).Date,
            Items = new SelectList(items.OrderBy(i => i.Name).Select(i => new { i.Id, Name = $"{i.Name} ({i.Code})" }), "Id", "Name", itemId),
            Stores = await StoreListAsync(storeId, activeOnly: false)
        };
        if (model.To < model.From) (model.From, model.To) = (model.To, model.From);
        if (itemId.HasValue)
        {
            model.Report = await Inventory.GetLedgerAsync(itemId.Value, storeId, model.From, model.To);
            if (model.Report == null) return NotFound();
        }
        return View(model);
    }
}
