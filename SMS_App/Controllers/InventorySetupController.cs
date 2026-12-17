using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS.Entities.Inventory;
using SMS_App.ViewModels.Inventory;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Inventory › Setup: which features are on (purchases, issues, damage &amp; approval, posting to Accounts),
/// and the stores, categories and units. Turning a feature off hides it; its history is kept.
/// </summary>
[Authorize(Policy = "SetupInventoryPolicy")]
public class InventorySetupController : InventoryControllerBase
{
    private static readonly string[] Tabs = { "settings", "stores", "categories", "units" };
    private readonly IAccountingManager _accounting;

    public InventorySetupController(IInventoryManager inventory, IAccountingManager accounting,
        IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
        _accounting = accounting;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string tab)
    {
        GlobalUI.PageTitle = "Inventory Setup";
        var settings = await Inventory.GetSettingsAsync();
        var accounts = await _accounting.GetAccountsAsync();
        var items = await Inventory.GetItemsAsync();

        var model = new InventorySetupVM
        {
            Tab = Tabs.Contains(tab) ? tab : "settings",
            Settings = new InventorySettingsFormVM
            {
                EnablePurchases = settings.EnablePurchases,
                EnableIssues = settings.EnableIssues,
                EnableDamage = settings.EnableDamage,
                DamageRequiresApproval = settings.DamageRequiresApproval,
                PostToAccounts = settings.PostToAccounts,
                PurchaseAccountId = settings.PurchaseAccountId,
                DefaultPaidFromAccountId = settings.DefaultPaidFromAccountId
            },
            Stores = await Inventory.GetStoresAsync(),
            Categories = await Inventory.GetCategoriesAsync(),
            Units = await Inventory.GetUnitsAsync(),
            CategoryItems = items.GroupBy(i => i.CategoryId).ToDictionary(g => g.Key, g => g.Count()),
            UnitItems = items.GroupBy(i => i.UnitId).ToDictionary(g => g.Key, g => g.Count()),
            PurchaseAccounts = new SelectList(
                accounts.Where(a => !a.IsCashOrBank && (a.IsActive || a.Id == settings.PurchaseAccountId))
                        .OrderBy(a => a.AccountType != AccountType.Expense).ThenBy(a => a.Code)
                        .Select(a => new { a.Id, Name = $"{a.Code} — {a.Name}" }),
                "Id", "Name", settings.PurchaseAccountId),
            CashAccounts = new SelectList(
                accounts.Where(a => a.IsCashOrBank && (a.IsActive || a.Id == settings.DefaultPaidFromAccountId))
                        .Select(a => new { a.Id, Name = $"{a.Code} — {a.Name}" }),
                "Id", "Name", settings.DefaultPaidFromAccountId),
            StoreQuantities = await Inventory.GetStoreQuantitiesAsync(),
            AccountsStartDate = (await _accounting.GetSettingsAsync())?.StartDate
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSettings([Bind(Prefix = "Settings")] InventorySettingsFormVM form)
    {
        var result = await Inventory.SaveSettingsAsync(new InventorySetting
        {
            EnablePurchases = form.EnablePurchases,
            EnableIssues = form.EnableIssues,
            EnableDamage = form.EnableDamage,
            DamageRequiresApproval = form.DamageRequiresApproval,
            PostToAccounts = form.PostToAccounts,
            PurchaseAccountId = form.PurchaseAccountId,
            DefaultPaidFromAccountId = form.DefaultPaidFromAccountId
        }, UserName);
        Report(result, "The inventory settings were saved.");
        return RedirectToAction(nameof(Index), new { tab = "settings" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveStore(InventoryStoreFormVM form)
    {
        var result = ModelState.IsValid
            ? await Inventory.SaveStoreAsync(new InventoryStore { Id = form.Id, Name = form.Name, Location = form.Location, IsActive = form.IsActive }, UserName)
            : InventoryResult.Fail(FirstError("Check the store details."));
        Report(result, "The store was saved.");
        return RedirectToAction(nameof(Index), new { tab = "stores" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStore(int id)
    {
        Report(await Inventory.DeleteStoreAsync(id), "The store was deleted.");
        return RedirectToAction(nameof(Index), new { tab = "stores" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(InventoryCategoryFormVM form)
    {
        var result = ModelState.IsValid
            ? await Inventory.SaveCategoryAsync(new InventoryCategory { Id = form.Id, Name = form.Name, Description = form.Description, IsActive = form.IsActive }, UserName)
            : InventoryResult.Fail(FirstError("Check the category details."));
        Report(result, "The category was saved.");
        return RedirectToAction(nameof(Index), new { tab = "categories" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        Report(await Inventory.DeleteCategoryAsync(id), "The category was deleted.");
        return RedirectToAction(nameof(Index), new { tab = "categories" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUnit(InventoryUnitFormVM form)
    {
        var result = ModelState.IsValid
            ? await Inventory.SaveUnitAsync(new InventoryUnit { Id = form.Id, Name = form.Name, IsActive = form.IsActive }, UserName)
            : InventoryResult.Fail(FirstError("Check the unit details."));
        Report(result, "The unit was saved.");
        return RedirectToAction(nameof(Index), new { tab = "units" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnit(int id)
    {
        Report(await Inventory.DeleteUnitAsync(id), "The unit was deleted.");
        return RedirectToAction(nameof(Index), new { tab = "units" });
    }
}
