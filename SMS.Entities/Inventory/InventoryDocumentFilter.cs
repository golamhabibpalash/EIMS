using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// What a document list is narrowed to.
    /// </summary>
    public class InventoryDocumentFilter
    {
        public InventoryDocType? DocType { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public InventoryDocStatus? Status { get; set; }
        public int? StoreId { get; set; }
        public int? SupplierId { get; set; }
        public int? EmployeeId { get; set; }
        public int? ItemId { get; set; }
        public string Search { get; set; }
        public int Take { get; set; } = 500;
    }
}
