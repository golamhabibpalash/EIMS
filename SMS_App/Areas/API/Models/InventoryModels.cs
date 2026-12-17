using System.Collections.Generic;

namespace SMS_App.Areas.API.Models;

// Projections for the mobile Inventory screens. Every rule (permissions, switched-off features,
// stock never below zero, damage approval, cancelling) stays server-side in IInventoryManager and
// InventoryAccess; these DTOs only carry what the app draws or sends. Entry types and statuses are
// sent as their English names (Purchase, Issue, Transfer, Damage, Adjustment, SupplierPayment /
// Pending, Posted, Rejected, Cancelled); dates as yyyy-MM-dd.

/// <summary>What the signed-in user may do in Inventory, and which features are switched on.</summary>
public class InventoryPermissionsDto
{
    public bool CanView { get; set; }
    public bool CanSetup { get; set; }
    public bool CanPurchase { get; set; }
    public bool CanIssue { get; set; }
    public bool CanTransfer { get; set; }
    public bool CanRecordDamage { get; set; }
    public bool CanApproveDamage { get; set; }
    public bool CanCancel { get; set; }
}

public class InventoryFeaturesDto
{
    public bool Purchases { get; set; }
    public bool Issues { get; set; }
    public bool Damage { get; set; }
    public bool DamageRequiresApproval { get; set; }
    public bool PostToAccounts { get; set; }
}

/// <summary>GET /API/Inventory/summary: the home card of the Inventory screen.</summary>
public class InventorySummaryDto
{
    public string Today { get; set; }
    public InventoryPermissionsDto Permissions { get; set; }
    public InventoryFeaturesDto Features { get; set; }
    public int Items { get; set; }
    public decimal StockValue { get; set; }
    public int LowStock { get; set; }
    public int OutOfStock { get; set; }
    public int PendingDamage { get; set; }
}

public class InventoryOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class InventoryItemOptionDto
{
    public int Id { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public string Unit { get; set; }
    public decimal AverageCost { get; set; }
    public bool IsActive { get; set; }
}

public class InventorySupplierOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Due { get; set; }
}

public class InventoryReasonDto
{
    public string Value { get; set; }
    public string Name { get; set; }
}

/// <summary>GET /API/Inventory/lookups: the choices the entry forms need, limited to what the user may record.</summary>
public class InventoryLookupsDto
{
    public List<InventoryOptionDto> Stores { get; set; } = new();
    public List<InventoryItemOptionDto> Items { get; set; } = new();
    public List<InventoryOptionDto> Categories { get; set; } = new();

    /// <summary>Only for users who may issue stock.</summary>
    public List<InventoryOptionDto> Employees { get; set; } = new();

    /// <summary>Only for users who may record purchases.</summary>
    public List<InventorySupplierOptionDto> Suppliers { get; set; } = new();

    /// <summary>Cash and bank accounts a purchase or supplier payment may be paid from (purchase users only).</summary>
    public List<InventoryOptionDto> PaidFromAccounts { get; set; } = new();
    public int? DefaultPaidFromAccountId { get; set; }

    public List<InventoryReasonDto> DamageReasons { get; set; } = new();

    /// <summary>Quantity on hand by store id, then item id (as strings, for JSON object keys).</summary>
    public Dictionary<string, Dictionary<string, decimal>> Available { get; set; } = new();
}

public class InventoryStockRowDto
{
    public int ItemId { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public string Unit { get; set; }
    public int? StoreId { get; set; }
    public string Store { get; set; }
    public decimal Quantity { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal AverageCost { get; set; }
    public decimal Value { get; set; }
    public bool IsLow { get; set; }
}

public class InventoryEntryListItemDto
{
    public int Id { get; set; }
    public string Type { get; set; }
    public string TypeName { get; set; }   // in the user's language
    public string DocNo { get; set; }
    public string Date { get; set; }
    public string Status { get; set; }
    public string StatusName { get; set; } // in the user's language
    public string Store { get; set; }
    public string ToStore { get; set; }
    public string Supplier { get; set; }
    public string Employee { get; set; }
    public string Reference { get; set; }
    public int Lines { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string CreatedBy { get; set; }
}

public class InventoryEntryLineDto
{
    public int ItemId { get; set; }
    public string ItemCode { get; set; }
    public string ItemName { get; set; }
    public string Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public string DamageReason { get; set; }
    public string DamageReasonName { get; set; } // in the user's language
    public string Note { get; set; }
}

public class InventoryAttachmentDto
{
    public int Id { get; set; }
    public string FileName { get; set; }
    public long Size { get; set; }
    public string ContentType { get; set; }

    /// <summary>Relative URL; fetch it with the same bearer token.</summary>
    public string Url { get; set; }
}

public class InventoryHistoryDto
{
    public string Action { get; set; }
    public string Note { get; set; }
    public string By { get; set; }
    public string At { get; set; } // yyyy-MM-ddTHH:mm:ss (institute time)
}

/// <summary>GET /API/Inventory/entries/{id}.</summary>
public class InventoryEntryDetailsDto : InventoryEntryListItemDto
{
    public string Remarks { get; set; }
    public string PaidFrom { get; set; }
    public string DecidedBy { get; set; }
    public string DecisionNote { get; set; }
    public string CancelledBy { get; set; }
    public string CancelReason { get; set; }
    public bool CanApprove { get; set; }
    public bool CanCancel { get; set; }
    public List<InventoryEntryLineDto> Items { get; set; } = new();
    public List<InventoryAttachmentDto> Attachments { get; set; } = new();
    public List<InventoryHistoryDto> History { get; set; } = new();
}

/// <summary>
/// POST /API/Inventory/entries body. Send it as JSON, or (to attach photos / PDFs) as
/// multipart/form-data with this object as JSON in the "entry" field and the files in "attachments".
/// </summary>
public class InventoryEntryCreateDto
{
    public string Type { get; set; }
    public string Date { get; set; } // yyyy-MM-dd; today when empty
    public int? StoreId { get; set; }
    public int? ToStoreId { get; set; }
    public int? SupplierId { get; set; }
    public int? EmployeeId { get; set; }
    public string Reference { get; set; }
    public string Remarks { get; set; }
    public decimal? PaidAmount { get; set; }
    public int? PaidFromAccountId { get; set; }
    public List<InventoryEntryLineCreateDto> Items { get; set; } = new();
}

public class InventoryEntryLineCreateDto
{
    public int ItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public string DamageReason { get; set; }
    public string Note { get; set; }
}

/// <summary>Body of approve / reject (note) and cancel (reason).</summary>
public class InventoryDecisionDto
{
    public string Note { get; set; }
    public string Reason { get; set; }
}

/// <summary>The outcome of a write: the entry id, a message and an optional warning (e.g. not posted to Accounts).</summary>
public class InventoryActionResultDto
{
    public bool Succeeded { get; set; }
    public int Id { get; set; }
    public string Message { get; set; }
    public string Warning { get; set; }
}

public class InventoryLedgerRowDto
{
    public int EntryId { get; set; }
    public string DocNo { get; set; }
    public string Type { get; set; }
    public string Date { get; set; }
    public string Store { get; set; }
    public string Party { get; set; }
    public decimal In { get; set; }
    public decimal Out { get; set; }
    public decimal Value { get; set; }
    public bool IsReversal { get; set; }
    public decimal Balance { get; set; }
}

/// <summary>GET /API/Inventory/items/{id}/ledger.</summary>
public class InventoryLedgerDto
{
    public int ItemId { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public string Unit { get; set; }
    public string From { get; set; }
    public string To { get; set; }
    public decimal Opening { get; set; }
    public decimal Closing { get; set; }
    public List<InventoryLedgerRowDto> Rows { get; set; } = new();
}

/// <summary>GET /API/Inventory/my-issues: what was issued to the signed-in employee.</summary>
public class InventoryMyIssueDto
{
    public int EntryId { get; set; }
    public string DocNo { get; set; }
    public string Date { get; set; }
    public string Item { get; set; }
    public string Unit { get; set; }
    public decimal Quantity { get; set; }
}
