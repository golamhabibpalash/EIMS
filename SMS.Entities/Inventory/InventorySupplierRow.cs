namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A supplier with what has been bought, paid and is still owed.
    /// </summary>
    public class InventorySupplierRow
    {
        public InventorySupplier Supplier { get; set; }
        public decimal Purchased { get; set; }
        public decimal Paid { get; set; }
        public decimal Due { get; set; }
    }
}
