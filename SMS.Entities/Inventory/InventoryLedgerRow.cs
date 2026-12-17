using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One line of an item's stock ledger.
    /// </summary>
    public class InventoryLedgerRow
    {
        public int DocumentId { get; set; }
        public string DocNo { get; set; }
        public InventoryDocType DocType { get; set; }
        public DateTime Date { get; set; }
        public string StoreName { get; set; }
        public string Party { get; set; }
        public decimal In { get; set; }
        public decimal Out { get; set; }
        public decimal Value { get; set; }
        public bool IsReversal { get; set; }
        /// <summary>Running quantity after this line (in the stores shown).</summary>
        public decimal Balance { get; set; }
    }
}
