using System;
using System.Collections.Generic;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// An item's stock ledger for a period, with opening and closing quantities.
    /// </summary>
    public class InventoryLedgerReport
    {
        public InventoryItem Item { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public decimal OpeningQuantity { get; set; }
        public List<InventoryLedgerRow> Rows { get; set; } = new();
        public decimal ClosingQuantity { get; set; }
    }
}
