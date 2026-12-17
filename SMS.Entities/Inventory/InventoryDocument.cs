using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One inventory entry: a purchase, issue, transfer, damage, adjustment or supplier payment.
    /// Documents are never edited or deleted once posted; a wrong one is cancelled, which writes
    /// reversing stock movements (and cancels its voucher), so the history stays complete.
    /// </summary>
    public class InventoryDocument : CommonProps
    {
        public InventoryDocType DocType { get; set; }

        /// <summary>PUR-2026-00001 / ISS- / TRF- / DMG- / ADJ- / SPY-, unique.</summary>
        [Required, StringLength(30), Display(Name = "No")]
        public string DocNo { get; set; }

        [Display(Name = "Date")]
        public DateTime DocDate { get; set; }

        public InventoryDocStatus Status { get; set; }

        /// <summary>The store stock comes into / goes out of (transfers: the store it leaves). Null for supplier payments.</summary>
        public int? StoreId { get; set; }
        public InventoryStore Store { get; set; }

        /// <summary>Transfers: the store it goes to.</summary>
        public int? ToStoreId { get; set; }
        public InventoryStore ToStore { get; set; }

        /// <summary>Purchases and supplier payments.</summary>
        public int? SupplierId { get; set; }
        public InventorySupplier Supplier { get; set; }

        /// <summary>Issues: who received the items.</summary>
        public int? EmployeeId { get; set; }
        public Employee Employee { get; set; }

        /// <summary>Supplier's bill / reference number.</summary>
        [StringLength(100), Display(Name = "Bill / Reference No")]
        public string Reference { get; set; }

        [StringLength(500), Display(Name = "Remarks")]
        public string Remarks { get; set; }

        /// <summary>Purchases: value of the lines. Supplier payments: the amount paid.</summary>
        public decimal TotalAmount { get; set; }

        /// <summary>Purchases: paid now (the rest is owed to the supplier). Supplier payments: = TotalAmount.</summary>
        public decimal PaidAmount { get; set; }

        /// <summary>The cash / bank account the money left (when anything was paid).</summary>
        public int? PaidFromAccountId { get; set; }

        /// <summary>Damage approval: who decided, when, and why (rejections).</summary>
        public string DecidedBy { get; set; }
        public DateTime? DecidedAt { get; set; }
        [StringLength(300)]
        public string DecisionNote { get; set; }

        public string CancelledBy { get; set; }
        public DateTime? CancelledAt { get; set; }
        [StringLength(300)]
        public string CancelReason { get; set; }

        public List<InventoryDocumentLine> Lines { get; set; } = new();
        public List<InventoryAttachment> Attachments { get; set; } = new();
        public List<InventoryDocumentHistory> History { get; set; } = new();
    }
}
