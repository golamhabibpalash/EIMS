using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.Inventory;
using SMS_App.Areas.API.Models;
using SMS_App.Utilities.Institutes;
using SMS_App.Utilities.Inventory;
using SMS_App.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Areas.API.Controllers;

/// <summary>
/// Mobile Inventory: the JWT counterpart of the web Inventory screens. It reuses
/// <see cref="IInventoryManager"/> for every rule and <see cref="InventoryAccess"/> for every
/// permission and feature-switch check, so the app can never do more than the web lets the same user
/// do. Staff see stock, record entries (purchase, issue, transfer, damage with photos, adjustment,
/// supplier payment), approve / reject damage and cancel entries, each behind its web permission;
/// any employee can see what was issued to them (<c>my-issues</c>).
/// </summary>
[Area("API")]
[Route("API/[controller]")]
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class InventoryController : ControllerBase
{
    private const string DateFormat = "yyyy-MM-dd";

    private readonly IInventoryManager _inventory;
    private readonly IAccountingManager _accounting;
    private readonly InventoryFileStore _files;
    private readonly IAuthorizationService _authorization;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public InventoryController(
        IInventoryManager inventory,
        IAccountingManager accounting,
        InventoryFileStore files,
        IAuthorizationService authorization,
        UserManager<ApplicationUser> userManager,
        IStringLocalizer<SharedResource> localizer)
    {
        _inventory = inventory;
        _accounting = accounting;
        _files = files;
        _authorization = authorization;
        _userManager = userManager;
        _localizer = localizer;
    }

    private static DateTime Today => InstituteClock.Now().Date;
    private string UserName => User?.Identity?.Name ?? "";

    // ---- Overview ------------------------------------------------------------------------------

    /// <summary>GET /API/Inventory/summary: permissions, switched-on features and the stock totals.</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var permissions = await PermissionsAsync();
        if (!HasAny(permissions)) return Denied();

        var settings = await _inventory.GetSettingsAsync();
        var dto = new InventorySummaryDto
        {
            Today = Today.ToString(DateFormat, CultureInfo.InvariantCulture),
            Permissions = permissions,
            Features = Features(settings),
        };
        if (permissions.CanView)
        {
            var stock = await _inventory.GetStockAsync();
            dto.Items = stock.Count;
            dto.StockValue = stock.Sum(r => r.Value);
            dto.LowStock = stock.Count(r => r.IsLow && r.Quantity > 0);
            dto.OutOfStock = stock.Count(r => r.Quantity <= 0);
        }
        if (settings.EnableDamage && settings.DamageRequiresApproval && permissions.CanApproveDamage)
            dto.PendingDamage = await _inventory.CountPendingDamageAsync();
        return Ok(dto);
    }

    /// <summary>GET /API/Inventory/lookups: stores, items, reasons and, by permission, employees, suppliers and accounts.</summary>
    [HttpGet("lookups")]
    public async Task<IActionResult> Lookups()
    {
        var permissions = await PermissionsAsync();
        if (!HasAny(permissions)) return Denied();

        var settings = await _inventory.GetSettingsAsync();
        var stock = (await _inventory.GetStockAsync()).ToDictionary(r => r.ItemId);
        var dto = new InventoryLookupsDto
        {
            Stores = (await _inventory.GetStoresAsync()).Where(s => s.IsActive).OrderBy(s => s.Name)
                .Select(s => new InventoryOptionDto { Id = s.Id, Name = s.Name }).ToList(),
            Categories = (await _inventory.GetCategoriesAsync()).Where(c => c.IsActive).OrderBy(c => c.Name)
                .Select(c => new InventoryOptionDto { Id = c.Id, Name = c.Name }).ToList(),
            Items = (await _inventory.GetItemsAsync())
                .Where(i => i.IsActive || stock.ContainsKey(i.Id))
                .OrderBy(i => i.Category?.Name).ThenBy(i => i.Name)
                .Select(i => new InventoryItemOptionDto
                {
                    Id = i.Id,
                    Code = i.Code,
                    Name = i.Name,
                    Category = i.Category?.Name,
                    Unit = i.Unit?.Name,
                    AverageCost = stock.TryGetValue(i.Id, out var row) ? row.AverageCost : 0,
                    IsActive = i.IsActive
                }).ToList(),
            DamageReasons = Enum.GetValues<InventoryDamageReason>()
                .Select(r => new InventoryReasonDto { Value = r.ToString(), Name = T(InventoryLabels.Reason(r)) }).ToList(),
            Available = (await _inventory.GetAvailableAsync()).ToDictionary(
                s => s.Key.ToString(CultureInfo.InvariantCulture),
                s => s.Value.ToDictionary(i => i.Key.ToString(CultureInfo.InvariantCulture), i => i.Value)),
        };

        if (permissions.CanIssue && settings.EnableIssues)
            dto.Employees = (await _inventory.GetEmployeeNamesAsync())
                .Select(e => new InventoryOptionDto { Id = e.Key, Name = e.Value }).ToList();

        if (permissions.CanPurchase && settings.EnablePurchases)
        {
            dto.Suppliers = (await _inventory.GetSupplierRowsAsync())
                .Where(s => s.Supplier.IsActive)
                .OrderBy(s => s.Supplier.Name)
                .Select(s => new InventorySupplierOptionDto { Id = s.Supplier.Id, Name = s.Supplier.Name, Due = s.Due }).ToList();
            dto.PaidFromAccounts = (await _accounting.GetAccountsAsync())
                .Where(a => a.IsCashOrBank && a.IsActive)
                .Select(a => new InventoryOptionDto { Id = a.Id, Name = a.Name }).ToList();
            dto.DefaultPaidFromAccountId = settings.DefaultPaidFromAccountId;
        }
        return Ok(dto);
    }

    // ---- Stock ---------------------------------------------------------------------------------

    /// <summary>GET /API/Inventory/stock?storeId=&amp;categoryId=&amp;lowOnly=&amp;search=</summary>
    [HttpGet("stock")]
    [Authorize(Policy = InventoryAccess.ViewPolicy)]
    public async Task<IActionResult> Stock(int? storeId = null, int? categoryId = null, bool lowOnly = false, string search = null)
    {
        var rows = await _inventory.GetStockAsync(storeId, categoryId, lowOnly);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(r => Contains(r.ItemName, term) || Contains(r.ItemCode, term)).ToList();
        }
        return Ok(rows.Select(r => new InventoryStockRowDto
        {
            ItemId = r.ItemId,
            Code = r.ItemCode,
            Name = r.ItemName,
            Category = r.CategoryName,
            Unit = r.UnitName,
            StoreId = r.StoreId,
            Store = r.StoreName,
            Quantity = r.Quantity,
            ReorderLevel = r.ReorderLevel,
            AverageCost = r.AverageCost,
            Value = r.Value,
            IsLow = r.IsLow
        }).ToList());
    }

    /// <summary>GET /API/Inventory/items/{id}/ledger?storeId=&amp;from=&amp;to= (default: this month).</summary>
    [HttpGet("items/{id:int}/ledger")]
    [Authorize(Policy = InventoryAccess.ViewPolicy)]
    public async Task<IActionResult> Ledger(int id, int? storeId = null, string from = null, string to = null)
    {
        if (!TryDate(from, new DateTime(Today.Year, Today.Month, 1), out var fromDate)
            || !TryDate(to, Today, out var toDate))
            return BadRequest(Message("Enter a valid date."));
        if (fromDate > toDate) return BadRequest(Message("The start date must be on or before the end date."));

        var report = await _inventory.GetLedgerAsync(id, storeId, fromDate, toDate);
        if (report?.Item == null) return NotFound(Message("Item not found."));
        return Ok(new InventoryLedgerDto
        {
            ItemId = report.Item.Id,
            Code = report.Item.Code,
            Name = report.Item.Name,
            Unit = report.Item.Unit?.Name,
            From = Day(report.From),
            To = Day(report.To),
            Opening = report.OpeningQuantity,
            Closing = report.ClosingQuantity,
            Rows = report.Rows.Select(r => new InventoryLedgerRowDto
            {
                EntryId = r.DocumentId,
                DocNo = r.DocNo,
                Type = r.DocType.ToString(),
                Date = Day(r.Date),
                Store = r.StoreName,
                Party = r.Party,
                In = r.In,
                Out = r.Out,
                Value = r.Value,
                IsReversal = r.IsReversal,
                Balance = r.Balance
            }).ToList()
        });
    }

    // ---- Entries -------------------------------------------------------------------------------

    /// <summary>
    /// GET /API/Inventory/entries?type=Damage&amp;status=Pending&amp;from=&amp;to=&amp;storeId=&amp;search=&amp;page=1&amp;pageSize=20
    /// (default: this month). Without a type the user needs "View Inventory".
    /// </summary>
    [HttpGet("entries")]
    public async Task<IActionResult> Entries(string type = null, string status = null, string from = null, string to = null,
        int? storeId = null, string search = null, int page = 1, int pageSize = 20)
    {
        InventoryDocType? docType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!TryType(type, out var parsed)) return BadRequest(Message("Unknown entry type."));
            docType = parsed;
        }
        InventoryDocStatus? docStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<InventoryDocStatus>(status, true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest(Message("Unknown status."));
            docStatus = parsed;
        }
        var allowed = docType.HasValue
            ? await InventoryAccess.CanViewAsync(_authorization, User, docType.Value)
            : await Can(InventoryAccess.ViewPolicy);
        if (!allowed) return Denied();

        if (!TryDate(from, new DateTime(Today.Year, Today.Month, 1), out var fromDate)
            || !TryDate(to, Today, out var toDate))
            return BadRequest(Message("Enter a valid date."));

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var rows = await _inventory.SearchDocumentsAsync(new InventoryDocumentFilter
        {
            DocType = docType,
            Status = docStatus,
            From = fromDate,
            To = toDate,
            StoreId = storeId,
            Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
        });
        return Ok(new PagedResultDto<InventoryEntryListItemDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = rows.Count,
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).Select(ListItem).ToList()
        });
    }

    /// <summary>GET /API/Inventory/entries/{id}: lines, attachments, history and what the user may do next.</summary>
    [HttpGet("entries/{id:int}")]
    public async Task<IActionResult> Entry(int id)
    {
        var doc = await _inventory.GetDocumentAsync(id);
        if (doc == null) return NotFound(Message("Entry not found."));
        if (!await InventoryAccess.CanViewAsync(_authorization, User, doc.DocType)) return Denied();

        string paidFrom = null;
        if (doc.PaidFromAccountId.HasValue)
            paidFrom = (await _accounting.GetAccountAsync(doc.PaidFromAccountId.Value))?.Name;

        var dto = new InventoryEntryDetailsDto
        {
            Remarks = doc.Remarks,
            PaidFrom = paidFrom,
            DecidedBy = doc.DecidedBy,
            DecisionNote = doc.DecisionNote,
            CancelledBy = doc.CancelledBy,
            CancelReason = doc.CancelReason,
            CanApprove = SMS.BLL.Managers.Inventory.InventoryRules.CanDecide(doc.DocType, doc.Status) && await Can(InventoryAccess.ApproveDamagePolicy),
            CanCancel = SMS.BLL.Managers.Inventory.InventoryRules.CanCancel(doc.Status) && await Can(InventoryAccess.CancelPolicy),
            Items = doc.Lines.Select(l => new InventoryEntryLineDto
            {
                ItemId = l.ItemId,
                ItemCode = l.Item?.Code,
                ItemName = l.Item?.Name,
                Unit = l.Item?.Unit?.Name,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                Amount = l.Amount,
                DamageReason = l.DamageReason?.ToString(),
                DamageReasonName = l.DamageReason.HasValue ? T(InventoryLabels.Reason(l.DamageReason)) : null,
                Note = l.Note
            }).ToList(),
            Attachments = doc.Attachments.Select(a => new InventoryAttachmentDto
            {
                Id = a.Id,
                FileName = a.FileName,
                Size = a.Size,
                ContentType = InventoryFileStore.ContentTypeFor(a.StoredName),
                Url = $"/API/Inventory/entries/{doc.Id}/attachments/{a.Id}"
            }).ToList(),
            History = doc.History.OrderBy(h => h.At).Select(h => new InventoryHistoryDto
            {
                Action = T(h.Action),
                Note = h.Note,
                By = h.By,
                At = h.At.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)
            }).ToList()
        };
        Fill(dto, doc);
        return Ok(dto);
    }

    /// <summary>GET /API/Inventory/entries/{id}/attachments/{fileId}: streams a photo / PDF of an entry the user may see.</summary>
    [HttpGet("entries/{id:int}/attachments/{fileId:int}")]
    public async Task<IActionResult> Attachment(int id, int fileId)
    {
        var doc = await _inventory.GetDocumentAsync(id);
        var file = doc?.Attachments.FirstOrDefault(a => a.Id == fileId);
        if (file == null) return NotFound(Message("File not found."));
        if (!await InventoryAccess.CanViewAsync(_authorization, User, doc.DocType)) return Denied();
        var stream = _files.OpenRead(file.StoredName);
        if (stream == null) return NotFound(Message("File not found."));
        return File(stream, InventoryFileStore.ContentTypeFor(file.StoredName), file.FileName);
    }

    /// <summary>
    /// POST /API/Inventory/entries: records an entry. JSON body, or multipart/form-data with the entry
    /// as JSON in "entry" and up to 5 JPG / PNG / PDF files (5 MB each) in "attachments".
    /// </summary>
    [HttpPost("entries")]
    [RequestSizeLimit(InventoryFileStore.MaxFiles * InventoryFileStore.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create()
    {
        InventoryEntryCreateDto body;
        List<IFormFile> files = new();
        try
        {
            if (Request.HasFormContentType)
            {
                var form = await Request.ReadFormAsync();
                body = JsonConvert.DeserializeObject<InventoryEntryCreateDto>(form["entry"].ToString());
                files = form.Files.Where(f => f.Name == "attachments").ToList();
            }
            else
            {
                using var reader = new StreamReader(Request.Body);
                body = JsonConvert.DeserializeObject<InventoryEntryCreateDto>(await reader.ReadToEndAsync());
            }
        }
        catch (JsonException)
        {
            body = null;
        }
        if (body == null) return BadRequest(Fail("Check the entry details."));
        if (!TryType(body.Type, out var type)) return BadRequest(Fail("Unknown entry type."));
        if (!await InventoryAccess.CanCreateAsync(_authorization, User, type)) return Denied();

        var settings = await _inventory.GetSettingsAsync();
        if (!InventoryAccess.IsEnabled(type, settings))
            return BadRequest(Fail("This feature is switched off in the inventory settings."));
        if (!TryDate(body.Date, Today, out var date)) return BadRequest(Fail("Enter a valid date."));

        var lines = new List<InventoryLineInput>();
        foreach (var line in body.Items ?? new List<InventoryEntryLineCreateDto>())
        {
            if (line == null || line.ItemId <= 0) continue;
            InventoryDamageReason? reason = null;
            if (!string.IsNullOrWhiteSpace(line.DamageReason))
            {
                if (!Enum.TryParse<InventoryDamageReason>(line.DamageReason, true, out var parsed) || !Enum.IsDefined(parsed))
                    return BadRequest(Fail("Choose the reason (damaged, expired, lost, …) on every line."));
                reason = parsed;
            }
            lines.Add(new InventoryLineInput
            {
                ItemId = line.ItemId,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice ?? 0,
                DamageReason = reason,
                Note = line.Note
            });
        }

        var (saved, fileError, fileArgs) = await _files.SaveAllAsync(files);
        if (fileError != null) return BadRequest(Fail(fileError, fileArgs));

        var result = await _inventory.CreateDocumentAsync(new InventoryDocumentInput
        {
            DocType = type,
            DocDate = date,
            StoreId = body.StoreId,
            ToStoreId = body.ToStoreId,
            SupplierId = body.SupplierId,
            EmployeeId = body.EmployeeId,
            Reference = body.Reference,
            Remarks = body.Remarks,
            PaidAmount = body.PaidAmount ?? 0,
            PaidFromAccountId = body.PaidFromAccountId ?? (body.PaidAmount > 0 ? settings.DefaultPaidFromAccountId : null),
            Lines = lines,
            Attachments = saved
        }, UserName, Today);

        if (!result.Ok)
        {
            _files.TryDelete(saved);
            return BadRequest(Fail(result));
        }
        var pending = type == InventoryDocType.Damage && settings.DamageRequiresApproval;
        return Ok(Done(result, pending
            ? "Saved and sent for approval. Stock is deducted once it is approved."
            : "The entry was saved."));
    }

    /// <summary>POST /API/Inventory/entries/{id}/approve { note }: approves a pending damage entry (stock is deducted).</summary>
    [HttpPost("entries/{id:int}/approve")]
    [Authorize(Policy = InventoryAccess.ApproveDamagePolicy)]
    public async Task<IActionResult> Approve(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryDecisionDto body) =>
        Outcome(await _inventory.ApproveDamageAsync(id, body?.Note, UserName), "Approved. The stock was deducted.");

    /// <summary>POST /API/Inventory/entries/{id}/reject { note }: rejects a pending damage entry; the note is required.</summary>
    [HttpPost("entries/{id:int}/reject")]
    [Authorize(Policy = InventoryAccess.ApproveDamagePolicy)]
    public async Task<IActionResult> Reject(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryDecisionDto body) =>
        Outcome(await _inventory.RejectDamageAsync(id, body?.Note, UserName), "Rejected. The stock was not changed.");

    /// <summary>POST /API/Inventory/entries/{id}/cancel { reason }: cancels an entry and puts its stock back.</summary>
    [HttpPost("entries/{id:int}/cancel")]
    [Authorize(Policy = InventoryAccess.CancelPolicy)]
    public async Task<IActionResult> Cancel(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InventoryDecisionDto body) =>
        Outcome(await _inventory.CancelDocumentAsync(id, body?.Reason ?? body?.Note, UserName), "The entry was cancelled and its stock put back.");

    // ---- Self-service --------------------------------------------------------------------------

    /// <summary>GET /API/Inventory/my-issues?from=&amp;to= (default: the last 12 months): stock issued to the signed-in employee.</summary>
    [HttpGet("my-issues")]
    public async Task<IActionResult> MyIssues(string from = null, string to = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        if (user.UserType != 'e' || user.ReferenceId <= 0)
            return StatusCode(StatusCodes.Status403Forbidden, Message("This area is for employee accounts."));
        if (!TryDate(from, Today.AddYears(-1).AddDays(1), out var fromDate) || !TryDate(to, Today, out var toDate))
            return BadRequest(Message("Enter a valid date."));

        var rows = await _inventory.GetIssueReportAsync(fromDate, toDate, user.ReferenceId);
        return Ok(rows.OrderByDescending(r => r.Date).ThenByDescending(r => r.DocumentId).Select(r => new InventoryMyIssueDto
        {
            EntryId = r.DocumentId,
            DocNo = r.DocNo,
            Date = Day(r.Date),
            Item = r.ItemName,
            Unit = r.UnitName,
            Quantity = r.Quantity
        }).ToList());
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private Task<bool> Can(string policy) => InventoryAccess.CanAsync(_authorization, User, policy);

    private async Task<InventoryPermissionsDto> PermissionsAsync()
    {
        var settings = await _inventory.GetSettingsAsync();
        var activeStores = (await _inventory.GetStoresAsync()).Count(s => s.IsActive);
        var issue = await Can(InventoryAccess.IssuePolicy);
        return new InventoryPermissionsDto
        {
            CanView = await Can(InventoryAccess.ViewPolicy),
            CanSetup = await Can(InventoryAccess.SetupPolicy),
            CanPurchase = await Can(InventoryAccess.PurchasePolicy),
            CanIssue = issue,
            CanTransfer = issue && activeStores > 1,
            CanRecordDamage = await Can(InventoryAccess.DamagePolicy),
            CanApproveDamage = await Can(InventoryAccess.ApproveDamagePolicy),
            CanCancel = await Can(InventoryAccess.CancelPolicy),
        };
    }

    private static bool HasAny(InventoryPermissionsDto p) =>
        p.CanView || p.CanSetup || p.CanPurchase || p.CanIssue || p.CanRecordDamage || p.CanApproveDamage || p.CanCancel;

    private static InventoryFeaturesDto Features(InventorySetting s) => new()
    {
        Purchases = s.EnablePurchases,
        Issues = s.EnableIssues,
        Damage = s.EnableDamage,
        DamageRequiresApproval = s.DamageRequiresApproval,
        PostToAccounts = s.PostToAccounts,
    };

    private InventoryEntryListItemDto ListItem(InventoryDocumentListItem d) => new()
    {
        Id = d.Id,
        Type = d.DocType.ToString(),
        TypeName = T(InventoryLabels.DocType(d.DocType)),
        DocNo = d.DocNo,
        Date = Day(d.DocDate),
        Status = d.Status.ToString(),
        StatusName = T(InventoryLabels.Status(d.Status)),
        Store = d.StoreName,
        ToStore = d.ToStoreName,
        Supplier = d.SupplierName,
        Employee = d.EmployeeName,
        Reference = d.Reference,
        Lines = d.LineCount,
        TotalQuantity = d.TotalQuantity,
        TotalAmount = d.TotalAmount,
        PaidAmount = d.PaidAmount,
        CreatedBy = d.CreatedBy
    };

    private void Fill(InventoryEntryListItemDto dto, InventoryDocument d)
    {
        dto.Id = d.Id;
        dto.Type = d.DocType.ToString();
        dto.TypeName = T(InventoryLabels.DocType(d.DocType));
        dto.DocNo = d.DocNo;
        dto.Date = Day(d.DocDate);
        dto.Status = d.Status.ToString();
        dto.StatusName = T(InventoryLabels.Status(d.Status));
        dto.Store = d.Store?.Name;
        dto.ToStore = d.ToStore?.Name;
        dto.Supplier = d.Supplier?.Name;
        dto.Employee = d.Employee?.EmployeeName;
        dto.Reference = d.Reference;
        dto.Lines = d.Lines.Count;
        dto.TotalQuantity = d.Lines.Sum(l => l.Quantity);
        dto.TotalAmount = d.TotalAmount;
        dto.PaidAmount = d.PaidAmount;
        dto.CreatedBy = d.CreatedBy;
    }

    private static bool TryType(string value, out InventoryDocType type) =>
        Enum.TryParse(value?.Trim(), true, out type) && Enum.IsDefined(type);

    private static bool TryDate(string value, DateTime fallback, out DateTime date)
    {
        if (string.IsNullOrWhiteSpace(value)) { date = fallback.Date; return true; }
        return DateTime.TryParseExact(value.Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static string Day(DateTime value) => value.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static bool Contains(string value, string term) =>
        value != null && value.Contains(term, StringComparison.OrdinalIgnoreCase);

    /// <summary>An English text (or template with {n} values) in the user's language.</summary>
    private string T(string english, params object[] args)
    {
        var template = _localizer[english ?? "Something went wrong."].Value;
        return args == null || args.Length == 0 ? template : string.Format(template, args);
    }

    private object Message(string english) => new { message = T(english) };

    private InventoryActionResultDto Fail(string english, params object[] args) =>
        new() { Succeeded = false, Message = T(english, args) };

    private InventoryActionResultDto Fail(InventoryResult result) => Fail(result.Error, result.ErrorArgs);

    private InventoryActionResultDto Done(InventoryResult result, string english) => new()
    {
        Succeeded = true,
        Id = result.Id,
        Message = T(english),
        Warning = string.IsNullOrEmpty(result.Warning) ? null : T(result.Warning)
    };

    private IActionResult Outcome(InventoryResult result, string successEnglish) =>
        result.Ok ? Ok(Done(result, successEnglish)) : BadRequest(Fail(result));

    private IActionResult Denied() =>
        StatusCode(StatusCodes.Status403Forbidden, Message("You do not have permission for this."));
}
