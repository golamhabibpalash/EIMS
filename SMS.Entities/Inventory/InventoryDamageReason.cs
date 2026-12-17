namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Why stock was written off (Damage &amp; Wastage).
    /// </summary>
    public enum InventoryDamageReason
    {
        Damaged = 1,
        Expired = 2,
        Lost = 3,
        Broken = 4,
        Wasted = 5,
        Other = 9
    }
}
