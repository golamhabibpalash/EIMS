using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One item on an inventory entry.
    /// </summary>
    public class InventoryDocumentLine
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public InventoryDocument Document { get; set; }

        public int ItemId { get; set; }
        public InventoryItem Item { get; set; }

        /// <summary>Positive, except on adjustments, where a negative quantity removes stock.</summary>
        public decimal Quantity { get; set; }

        /// <summary>Purchases and stock-adding adjustments: price per unit.</summary>
        public decimal UnitPrice { get; set; }

        public decimal Amount { get; set; }

        /// <summary>Damage &amp; Wastage only.</summary>
        public InventoryDamageReason? DamageReason { get; set; }

        [StringLength(300)]
        public string Note { get; set; }
    }
}
