namespace SMS.Entities.Inventory
{
    /// <summary>
    /// One line of a new document.
    /// </summary>
    public class InventoryLineInput
    {
        public int ItemId { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public InventoryDamageReason? DamageReason { get; set; }
        public string Note { get; set; }
    }
}
