using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One written-off line for the damage &amp; wastage report.
    /// </summary>
    public class InventoryDamageReportRow
    {
        public int DocumentId { get; set; }
        public string DocNo { get; set; }
        public DateTime Date { get; set; }
        public string StoreName { get; set; }
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public InventoryDamageReason Reason { get; set; }
        public decimal Quantity { get; set; }
        /// <summary>Cost of the stock lost (from the movement written on approval).</summary>
        public decimal Value { get; set; }
        public string Note { get; set; }
    }
}
