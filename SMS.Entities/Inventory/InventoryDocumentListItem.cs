using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A row of a document list.
    /// </summary>
    public class InventoryDocumentListItem
    {
        public int Id { get; set; }
        public InventoryDocType DocType { get; set; }
        public string DocNo { get; set; }
        public DateTime DocDate { get; set; }
        public InventoryDocStatus Status { get; set; }
        public string StoreName { get; set; }
        public string ToStoreName { get; set; }
        public string SupplierName { get; set; }
        public string EmployeeName { get; set; }
        public string Reference { get; set; }
        public string Remarks { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public int LineCount { get; set; }
        public decimal TotalQuantity { get; set; }
        public string CreatedBy { get; set; }
    }
}
