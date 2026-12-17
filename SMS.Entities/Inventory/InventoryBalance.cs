namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Σ quantity and value of an item's movements in one store, as the rules need them.
    /// </summary>
    public class InventoryBalance
    {
        public int ItemId { get; set; }
        public int StoreId { get; set; }
        public decimal Quantity { get; set; }
        public decimal Value { get; set; }
    }
}
