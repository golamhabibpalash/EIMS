using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One issued line for the issue report.
    /// </summary>
    public class InventoryIssueReportRow
    {
        public int DocumentId { get; set; }
        public string DocNo { get; set; }
        public DateTime Date { get; set; }
        public string EmployeeName { get; set; }
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Value { get; set; }
    }
}
