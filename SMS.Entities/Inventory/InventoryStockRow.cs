using System;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Quantity and value of one item in one store (or all stores when StoreId is null).
    /// </summary>
    public class InventoryStockRow
    {
        public int ItemId { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string CategoryName { get; set; }
        public string UnitName { get; set; }
        public int? StoreId { get; set; }
        public string StoreName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Value { get; set; }
        public decimal ReorderLevel { get; set; }
        public bool ItemIsActive { get; set; }
        public decimal AverageCost => Quantity > 0 ? Math.Round(Value / Quantity, 2, MidpointRounding.AwayFromZero) : 0;
        public bool IsLow => ReorderLevel > 0 && Quantity <= ReorderLevel;
    }
}
