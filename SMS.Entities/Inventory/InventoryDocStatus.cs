namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Where a document stands. Only <see cref="Posted"/> documents have moved stock.
    /// </summary>
    public enum InventoryDocStatus
    {
        /// <summary>Done: its stock movements are in the books.</summary>
        Posted = 1,
        /// <summary>A damage entry waiting for approval; stock is not touched yet.</summary>
        Pending = 2,
        /// <summary>A damage entry the approver turned down; stock is not touched.</summary>
        Rejected = 3,
        /// <summary>Withdrawn. If it had been posted, reversing movements put the stock back.</summary>
        Cancelled = 4
    }
}
