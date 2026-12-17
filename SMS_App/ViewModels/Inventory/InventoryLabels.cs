using SMS.Entities.Inventory;
using System.Globalization;

namespace SMS_App.ViewModels.Inventory;

/// <summary>English labels (localization keys) and badge styles for inventory values; views wrap them in L[...].</summary>
public static class InventoryLabels
{
    public static string DocType(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase => "Purchase",
        InventoryDocType.Issue => "Issue",
        InventoryDocType.Transfer => "Store Transfer",
        InventoryDocType.Damage => "Damage & Wastage",
        InventoryDocType.Adjustment => "Stock Adjustment",
        _ => "Supplier Payment"
    };

    /// <summary>Page title of each list.</summary>
    public static string ListTitle(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase => "Purchases",
        InventoryDocType.Issue => "Issue to Employees",
        InventoryDocType.Transfer => "Store Transfers",
        InventoryDocType.Damage => "Damage & Wastage",
        InventoryDocType.Adjustment => "Stock Adjustments",
        _ => "Supplier Payments"
    };

    /// <summary>Title of the new-entry form.</summary>
    public static string NewTitle(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase => "New Purchase",
        InventoryDocType.Issue => "Issue Items",
        InventoryDocType.Transfer => "Transfer Stock",
        InventoryDocType.Damage => "Record Damage / Wastage",
        InventoryDocType.Adjustment => "Adjust Stock",
        _ => "Pay Supplier"
    };

    /// <summary>The list action of each type (InventoryEntriesController).</summary>
    public static string ListAction(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase => "Purchases",
        InventoryDocType.Issue => "Issues",
        InventoryDocType.Transfer => "Transfers",
        InventoryDocType.Damage => "Damage",
        InventoryDocType.Adjustment => "Adjustments",
        _ => "Payments"
    };

    public static string Icon(InventoryDocType type) => type switch
    {
        InventoryDocType.Purchase => "fa fa-cart-plus",
        InventoryDocType.Issue => "fa fa-hand-holding",
        InventoryDocType.Transfer => "fa fa-exchange-alt",
        InventoryDocType.Damage => "fa fa-heart-broken",
        InventoryDocType.Adjustment => "fa fa-sliders-h",
        _ => "fa fa-money-bill-wave"
    };

    public static string Status(InventoryDocStatus status) => status switch
    {
        InventoryDocStatus.Posted => "Posted",
        InventoryDocStatus.Pending => "Pending approval",
        InventoryDocStatus.Rejected => "Rejected",
        _ => "Cancelled"
    };

    public static string StatusBadge(InventoryDocStatus status) => status switch
    {
        InventoryDocStatus.Posted => "b-green",
        InventoryDocStatus.Pending => "b-amber",
        InventoryDocStatus.Rejected => "b-red",
        _ => "b-grey"
    };

    public static string Reason(InventoryDamageReason? reason) => reason switch
    {
        InventoryDamageReason.Damaged => "Damaged",
        InventoryDamageReason.Expired => "Expired",
        InventoryDamageReason.Lost => "Lost",
        InventoryDamageReason.Broken => "Broken",
        InventoryDamageReason.Wasted => "Wasted",
        InventoryDamageReason.Other => "Other",
        _ => ""
    };

    /// <summary>A quantity without trailing zeros: 12, 2.5, 0.125.</summary>
    public static string Qty(decimal quantity) => quantity.ToString("#,##0.###", CultureInfo.InvariantCulture);

    /// <summary>Same, for an &lt;input type="number"&gt; (no thousands separator).</summary>
    public static string QtyInput(decimal quantity) => quantity.ToString("0.###", CultureInfo.InvariantCulture);

    public static string FileSize(long bytes) => bytes >= 1024 * 1024
        ? (bytes / 1024d / 1024d).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
        : System.Math.Max(1, bytes / 1024).ToString(CultureInfo.InvariantCulture) + " KB";
}
