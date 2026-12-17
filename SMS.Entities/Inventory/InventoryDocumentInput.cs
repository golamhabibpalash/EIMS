using System;
using System.Collections.Generic;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A new document as entered on a form.
    /// </summary>
    public class InventoryDocumentInput
    {
        public InventoryDocType DocType { get; set; }
        public DateTime DocDate { get; set; }
        public int? StoreId { get; set; }
        public int? ToStoreId { get; set; }
        public int? SupplierId { get; set; }
        public int? EmployeeId { get; set; }
        public string Reference { get; set; }
        public string Remarks { get; set; }
        /// <summary>Purchases: paid now. Supplier payments: the amount.</summary>
        public decimal PaidAmount { get; set; }
        public int? PaidFromAccountId { get; set; }
        public List<InventoryLineInput> Lines { get; set; } = new();
        /// <summary>Uploaded files, already checked and stored by the caller.</summary>
        public List<InventoryAttachmentInput> Attachments { get; set; } = new();
    }
}
