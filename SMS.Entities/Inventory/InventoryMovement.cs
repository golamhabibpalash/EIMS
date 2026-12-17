using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One change to the quantity of an item in a store: the stock ledger. Rows are only ever added.
    /// Quantity and Value are signed (+ in, - out); the item's average cost is Σ Value / Σ Quantity.
    /// </summary>
    public class InventoryMovement
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public InventoryDocument Document { get; set; }

        public int ItemId { get; set; }
        public InventoryItem Item { get; set; }

        public int StoreId { get; set; }
        public InventoryStore Store { get; set; }

        public DateTime MovementDate { get; set; }

        public decimal Quantity { get; set; }

        public decimal Value { get; set; }

        /// <summary>Written when the document was cancelled, undoing one of its earlier movements.</summary>
        public bool IsReversal { get; set; }

        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
