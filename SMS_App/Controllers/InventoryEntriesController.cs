using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SchoolManagementSystem;
using SMS.BLL.Contracts;
using SMS.BLL.Managers.Inventory;
using SMS.Entities.Inventory;
using SMS_App.Utilities.Inventory;
using SMS_App.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Inventory entries: purchases, issues to employees, store transfers, damage &amp; wastage (with approval),
/// stock adjustments / opening stock and supplier payments. Entries are never edited; a wrong one is
/// cancelled (stock is put back and its voucher cancelled) so the history stays complete.
/// </summary>
public class InventoryEntriesController : InventoryControllerBase
{
    private readonly IAccountingManager _accounting;
    private readonly InventoryFileStore _files;

    public InventoryEntriesController(IInventoryManager inventory, IAccountingManager accounting, InventoryFileStore files,
        IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
        : base(inventory, authorization, localizer)
    {
        _accounting = accounting;
        _files = files;
    }

    // ---- Lists (one menu item each) ---------------------------------------------------------

    [HttpGet]
    public Task<IActionResult> Purchases(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.Purchase, from, to, status, storeId, search);

    [HttpGet]
    public Task<IActionResult> Issues(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.Issue, from, to, status, storeId, search);

    [HttpGet]
    public Task<IActionResult> Transfers(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.Transfer, from, to, status, storeId, search);

    [HttpGet]
    public Task<IActionResult> Damage(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.Damage, from, to, status, storeId, search);

    [HttpGet]
    public Task<IActionResult> Adjustments(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.Adjustment, from, to, status, storeId, search);

    [HttpGet]
    public Task<IActionResult> Payments(DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search) =>
        ListAsync(InventoryDocType.SupplierPayment, from, to, status, storeId, search);

    private async Task<IActionResult> ListAsync(InventoryDocType type, DateTime? from, DateTime? to, InventoryDocStatus? status, int? storeId, string search)
    {
        if (!await CanViewAsync(type)) return Forbid();
        GlobalUI.PageTitle = InventoryLabels.ListTitle(type);
        var settings = await Inventory.GetSettingsAsync();
        var activeStores = (await Inventory.GetStoresAsync()).Count(s => s.IsActive);

        var model = new InventoryEntryIndexVM
        {
            DocType = type,
            From = (from ?? new DateTime(Today.Year, Today.Month, 1)).Date,
            To = (to ?? Today).Date,
            Status = status,
            StoreId = storeId,
            Search = search,
            Stores = await StoreListAsync(storeId, activeOnly: false),
            FeatureOff = !IsEnabled(type, settings),
            NeedsSecondStore = type == InventoryDocType.Transfer && activeStores < 2,
            CanCreate = await CanCreateAsync(type)
        };
        if (model.To < model.From) (model.From, model.To) = (model.To, model.From);
        model.CanCreate = model.CanCreate && !model.FeatureOff && !model.NeedsSecondStore;
        if (type == InventoryDocType.Damage)
        {
            model.PendingCount = await Inventory.CountPendingDamageAsync();
            model.CanApprove = await CanAsync("ApproveDamageInventoryPolicy");
        }
        model.Entries = await Inventory.SearchDocumentsAsync(new InventoryDocumentFilter
        {
            DocType = type,
            // Pending damage stays on the list whatever its date, so nothing waits unseen.
            From = status == InventoryDocStatus.Pending ? null : model.From,
            To = status == InventoryDocStatus.Pending ? null : model.To,
            Status = status,
            StoreId = storeId,
            Search = search
        });
        return View("Index", model);
    }

    // ---- New entry -----------------------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Create(InventoryDocType type, int? supplierId)
    {
        if (!Enum.IsDefined(typeof(InventoryDocType), type)) return NotFound();
        if (!await CanCreateAsync(type)) return Forbid();
        var settings = await Inventory.GetSettingsAsync();
        if (!IsEnabled(type, settings))
        {
            TempData["error"] = Text("This feature is switched off in the inventory settings.");
            return RedirectToAction(InventoryLabels.ListAction(type));
        }

        var stores = (await Inventory.GetStoresAsync()).Where(s => s.IsActive).ToList();
        var form = new InventoryEntryFormVM
        {
            DocType = type,
            DocDate = Today,
            StoreId = stores.Count == 1 ? stores[0].Id : stores.FirstOrDefault()?.Id,
            SupplierId = supplierId,
            PaidFromAccountId = settings.DefaultPaidFromAccountId
        };
        GlobalUI.PageTitle = InventoryLabels.NewTitle(type);
        return View("Create", await WithListsAsync(form, settings));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(InventoryFileStore.MaxFiles * InventoryFileStore.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(InventoryEntryFormVM form, List<IFormFile> attachments)
    {
        if (!Enum.IsDefined(typeof(InventoryDocType), form.DocType)) return NotFound();
        if (!await CanCreateAsync(form.DocType)) return Forbid();
        var settings = await Inventory.GetSettingsAsync();

        if (ModelState.IsValid)
        {
            var (saved, fileError, fileArgs) = await _files.SaveAllAsync(attachments);
            if (fileError != null)
            {
                ModelState.AddModelError(string.Empty, Text(fileError, fileArgs));
            }
            else
            {
                var result = await Inventory.CreateDocumentAsync(ToInput(form, saved), UserName, Today);
                if (result.Ok)
                {
                    var pending = form.DocType == InventoryDocType.Damage && settings.DamageRequiresApproval;
                    Report(result, pending
                        ? "Saved and sent for approval. Stock is deducted once it is approved."
                        : "The entry was saved.");
                    return RedirectToAction(nameof(Details), new { id = result.Id });
                }
                _files.TryDelete(saved);
                ModelState.AddModelError(string.Empty, Text(result));
            }
        }
        else
        {
            var message = FirstError("Check the entry details.");
            ModelState.Clear();
            ModelState.AddModelError(string.Empty, message);
        }

        GlobalUI.PageTitle = InventoryLabels.NewTitle(form.DocType);
        return View("Create", await WithListsAsync(form, settings));
    }

    // ---- One entry -----------------------------------------------------------------------------

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doc = await Inventory.GetDocumentAsync(id);
        if (doc == null) return NotFound();
        if (!await CanViewAsync(doc.DocType)) return Forbid();
        GlobalUI.PageTitle = doc.DocNo;

        string paidFrom = null;
        if (doc.PaidFromAccountId.HasValue)
            paidFrom = (await _accounting.GetAccountAsync(doc.PaidFromAccountId.Value))?.Name;
        return View(new InventoryEntryDetailsVM
        {
            Document = doc,
            EmployeeName = doc.Employee?.EmployeeName,
            PaidFromName = paidFrom,
            CanApprove = InventoryRules.CanDecide(doc.DocType, doc.Status) && await CanAsync("ApproveDamageInventoryPolicy"),
            CanCancel = InventoryRules.CanCancel(doc.Status) && await CanAsync("CancelInventoryPolicy"),
            CanSeeVouchers = await CanAsync("IndexVouchersPolicy")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ApproveDamageInventoryPolicy")]
    public async Task<IActionResult> Approve(int id, string note)
    {
        Report(await Inventory.ApproveDamageAsync(id, note, UserName), "Approved. The stock was deducted.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "ApproveDamageInventoryPolicy")]
    public async Task<IActionResult> Reject(int id, string note)
    {
        Report(await Inventory.RejectDamageAsync(id, note, UserName), "Rejected. The stock was not changed.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CancelInventoryPolicy")]
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        Report(await Inventory.CancelDocumentAsync(id, reason, UserName), "The entry was cancelled and its stock put back.");
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Streams an attachment to a user who may see its entry.</summary>
    [HttpGet]
    public async Task<IActionResult> Attachment(int id, int fileId, bool download = false)
    {
        var doc = await Inventory.GetDocumentAsync(id);
        var file = doc?.Attachments.FirstOrDefault(a => a.Id == fileId);
        if (file == null) return NotFound();
        if (!await CanViewAsync(doc.DocType)) return Forbid();
        var stream = _files.OpenRead(file.StoredName);
        if (stream == null) return NotFound();
        var contentType = InventoryFileStore.ContentTypeFor(file.StoredName);
        return download ? File(stream, contentType, file.FileName) : File(stream, contentType);
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static string CreatePolicy(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase or InventoryDocType.SupplierPayment => "PurchaseInventoryPolicy",
        InventoryDocType.Issue or InventoryDocType.Transfer => "IssueInventoryPolicy",
        InventoryDocType.Damage => "DamageInventoryPolicy",
        _ => "SetupInventoryPolicy"
    };

    private Task<bool> CanCreateAsync(InventoryDocType type) => CanAsync(CreatePolicy(type));

    /// <summary>Anyone who may view inventory, record this kind of entry, or (damage) approve it.</summary>
    private async Task<bool> CanViewAsync(InventoryDocType type) =>
        await CanAsync("IndexInventoryPolicy")
        || await CanCreateAsync(type)
        || (type == InventoryDocType.Damage && await CanAsync("ApproveDamageInventoryPolicy"));

    private static bool IsEnabled(InventoryDocType type, InventorySetting settings) => type switch
    {
        InventoryDocType.Purchase or InventoryDocType.SupplierPayment => settings.EnablePurchases,
        InventoryDocType.Issue => settings.EnableIssues,
        InventoryDocType.Damage => settings.EnableDamage,
        _ => true
    };

    private static InventoryDocumentInput ToInput(InventoryEntryFormVM form, List<InventoryAttachmentInput> files) => new()
    {
        DocType = form.DocType,
        DocDate = form.DocDate,
        StoreId = form.StoreId,
        ToStoreId = form.ToStoreId,
        SupplierId = form.SupplierId,
        EmployeeId = form.EmployeeId,
        Reference = form.Reference,
        Remarks = form.Remarks,
        PaidAmount = form.PaidAmount ?? 0,
        PaidFromAccountId = form.PaidFromAccountId,
        Lines = (form.Lines ?? new List<InventoryEntryLineVM>())
            .Where(l => l != null && l.ItemId > 0)
            .Select(l => new InventoryLineInput
            {
                ItemId = l.ItemId,
                Quantity = l.Quantity ?? 0,
                UnitPrice = l.UnitPrice ?? 0,
                DamageReason = l.DamageReason,
                Note = l.Note
            }).ToList(),
        Attachments = files ?? new List<InventoryAttachmentInput>()
    };

    private async Task<InventoryEntryFormVM> WithListsAsync(InventoryEntryFormVM form, InventorySetting settings)
    {
        var type = form.DocType;
        form.Today = Today;
        form.RequiresApproval = settings.DamageRequiresApproval;
        form.PostToAccounts = settings.PostToAccounts;
        form.Stores = await StoreListAsync(form.StoreId);
        form.Lines ??= new List<InventoryEntryLineVM>();

        if (type is InventoryDocType.Purchase or InventoryDocType.SupplierPayment)
        {
            var suppliers = await Inventory.GetSupplierRowsAsync();
            form.SupplierDues = suppliers.ToDictionary(s => s.Supplier.Id, s => s.Due);
            var choices = suppliers.Where(s => s.Supplier.IsActive || s.Supplier.Id == form.SupplierId);
            if (type == InventoryDocType.SupplierPayment) choices = choices.Where(s => s.Due > 0 || s.Supplier.Id == form.SupplierId);
            form.Suppliers = new SelectList(choices.OrderBy(s => s.Supplier.Name).Select(s => new { s.Supplier.Id, s.Supplier.Name }), "Id", "Name", form.SupplierId);
            var cash = (await _accounting.GetAccountsAsync()).Where(a => a.IsCashOrBank && a.IsActive);
            form.PaidFromAccounts = new SelectList(cash, "Id", "Name", form.PaidFromAccountId);
        }
        if (type == InventoryDocType.Issue)
        {
            var employees = await Inventory.GetEmployeeNamesAsync();
            form.Employees = new SelectList(employees, "Key", "Value", form.EmployeeId);
        }

        if (InventoryRules.HasStockLines(type))
        {
            var stock = (await Inventory.GetStockAsync()).ToDictionary(r => r.ItemId);
            var adding = type is InventoryDocType.Purchase or InventoryDocType.Adjustment;
            form.Items = (await Inventory.GetItemsAsync())
                .Where(i => i.IsActive || !adding || form.Lines.Any(l => l.ItemId == i.Id))
                .Where(i => i.IsActive || stock.ContainsKey(i.Id))
                .OrderBy(i => i.Category?.Name).ThenBy(i => i.Name)
                .Select(i => new InventoryItemOptionVM
                {
                    Id = i.Id,
                    Code = i.Code,
                    Name = i.Name,
                    Category = i.Category?.Name,
                    Unit = i.Unit?.Name,
                    AverageCost = stock.TryGetValue(i.Id, out var row) ? row.AverageCost : 0,
                    IsActive = i.IsActive
                }).ToList();
            form.Available = await Inventory.GetAvailableAsync();
            if (form.Lines.Count == 0) form.Lines.Add(new InventoryEntryLineVM());
        }
        return form;
    }
}
