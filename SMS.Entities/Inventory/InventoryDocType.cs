namespace SMS.Entities.Inventory
{
    /// <summary>
    /// What an inventory document records. Stored as int; never renumber.
    /// </summary>
    public enum InventoryDocType
    {
        /// <summary>Stock in from a supplier (or a cash purchase).</summary>
        Purchase = 1,
        /// <summary>Stock out to an employee.</summary>
        Issue = 2,
        /// <summary>Stock moved from one store to another.</summary>
        Transfer = 3,
        /// <summary>Damaged, expired, lost, broken or wasted stock written off.</summary>
        Damage = 4,
        /// <summary>Opening stock or a stock-count correction (+ or -).</summary>
        Adjustment = 5,
        /// <summary>Money paid to a supplier against what is owed (no stock lines).</summary>
        SupplierPayment = 6
    }
}
