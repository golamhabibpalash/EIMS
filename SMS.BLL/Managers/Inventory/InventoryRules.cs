using SMS.BLL.Managers.Accounting;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SMS.BLL.Managers.Inventory
{
    /// <summary>
    /// The pure inventory rules (no database): numbering, line checks, average-cost valuation,
    /// approval states and supplier dues. Covered by SMS.Tests/Inventory.
    /// </summary>
    public static class InventoryRules
    {
        /// <summary>Largest quantity or money amount accepted on a line (fits decimal(18,3) / (18,2) with room).</summary>
        public const decimal MaxValue = 999_999_999m;

        public static string Prefix(InventoryDocType type) => type switch
        {
            InventoryDocType.Purchase => "PUR",
            InventoryDocType.Issue => "ISS",
            InventoryDocType.Transfer => "TRF",
            InventoryDocType.Damage => "DMG",
            InventoryDocType.Adjustment => "ADJ",
            InventoryDocType.SupplierPayment => "SPY",
            _ => "INV"
        };

        /// <summary>PUR-2026- … : numbering restarts every year.</summary>
        public static string NumberPrefix(InventoryDocType type, DateTime date) => $"{Prefix(type)}-{date:yyyy}-";

        public static string NextNumber(string prefix, string lastNo) => AccountingRules.NextNumber(prefix, lastNo);

        public static decimal Qty(decimal value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

        public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

        public static bool HasStockLines(InventoryDocType type) => type != InventoryDocType.SupplierPayment;

        /// <summary>
        /// Checks and tidies the lines of a new document. Quantities must be positive (adjustments:
        /// non-zero, negative removes stock), an item may appear only once, damage lines need a reason.
        /// </summary>
        public static (List<InventoryLineInput> Lines, string Error) ValidateLines(InventoryDocType type, IEnumerable<InventoryLineInput> input)
        {
            var lines = (input ?? Enumerable.Empty<InventoryLineInput>())
                .Where(l => l != null && (l.ItemId > 0 || l.Quantity != 0))
                .Select(l => new InventoryLineInput
                {
                    ItemId = l.ItemId,
                    Quantity = Qty(l.Quantity),
                    UnitPrice = Money(l.UnitPrice),
                    DamageReason = l.DamageReason,
                    Note = string.IsNullOrWhiteSpace(l.Note) ? null : Trim(l.Note.Trim(), 300)
                })
                .ToList();

            if (lines.Count == 0) return (null, "Add at least one item.");
            if (lines.Any(l => l.ItemId <= 0)) return (null, "Choose the item on every line.");
            if (lines.GroupBy(l => l.ItemId).Any(g => g.Count() > 1)) return (null, "The same item is listed twice. Put the whole quantity on one line.");

            foreach (var l in lines)
            {
                if (type == InventoryDocType.Adjustment ? l.Quantity == 0 : l.Quantity <= 0)
                    return (null, type == InventoryDocType.Adjustment
                        ? "Enter the quantity to add (positive) or remove (negative) on every line."
                        : "Enter a quantity greater than zero on every line.");
                if (Math.Abs(l.Quantity) > MaxValue) return (null, "A quantity is too large.");
                if (l.UnitPrice < 0) return (null, "A price cannot be negative.");
                if (l.UnitPrice > MaxValue) return (null, "A price is too large.");
                if (type == InventoryDocType.Damage && (l.DamageReason == null || !Enum.IsDefined(typeof(InventoryDamageReason), l.DamageReason.Value)))
                    return (null, "Choose the reason (damaged, expired, lost, …) on every line.");
                if (type != InventoryDocType.Damage) l.DamageReason = null;
                if (type != InventoryDocType.Purchase && type != InventoryDocType.Adjustment) l.UnitPrice = 0;
                if (type == InventoryDocType.Adjustment && l.Quantity < 0) l.UnitPrice = 0;
            }
            return (lines, null);
        }

        /// <summary>
        /// Value of stock leaving at the item's moving average cost (all stores together). Taking the
        /// last of the stock takes all of its remaining value, so no rounding residue is left behind.
        /// </summary>
        public static decimal OutgoingValue(decimal quantity, decimal onHandQuantity, decimal onHandValue)
        {
            if (quantity <= 0 || onHandQuantity <= 0) return 0;
            if (quantity >= onHandQuantity) return onHandValue;
            return Money(quantity * onHandValue / onHandQuantity);
        }

        public static decimal AverageCost(decimal quantity, decimal value) =>
            quantity > 0 ? Money(value / quantity) : 0;

        /// <summary>Can a document in <paramref name="status"/> still be cancelled?</summary>
        public static bool CanCancel(InventoryDocStatus status) =>
            status == InventoryDocStatus.Posted || status == InventoryDocStatus.Pending;

        /// <summary>Only a pending damage entry can be approved or rejected.</summary>
        public static bool CanDecide(InventoryDocType type, InventoryDocStatus status) =>
            type == InventoryDocType.Damage && status == InventoryDocStatus.Pending;

        /// <summary>What the school owes a supplier: opening due + unpaid part of purchases − payments.</summary>
        public static decimal SupplierDue(decimal openingDue, decimal purchased, decimal paidAtPurchase, decimal payments) =>
            Money(openingDue + purchased - paidAtPurchase - payments);

        public static string Trim(string value, int max) => AccountingRules.Trim(value, max);

        public static string DocTypeName(InventoryDocType type) => type switch
        {
            InventoryDocType.Purchase => "Purchase",
            InventoryDocType.Issue => "Issue",
            InventoryDocType.Transfer => "Transfer",
            InventoryDocType.Damage => "Damage & Wastage",
            InventoryDocType.Adjustment => "Stock Adjustment",
            InventoryDocType.SupplierPayment => "Supplier Payment",
            _ => type.ToString()
        };
    }
}
