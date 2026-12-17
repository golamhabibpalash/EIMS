using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Something the school keeps in stock.
    /// </summary>
    public class InventoryItem : CommonProps
    {
        [Required, StringLength(30), Display(Name = "Item Code")]
        public string Code { get; set; }

        [Required, StringLength(150), Display(Name = "Item Name")]
        public string Name { get; set; }

        [Display(Name = "Category")]
        public int CategoryId { get; set; }
        public InventoryCategory Category { get; set; }

        [Display(Name = "Unit")]
        public int UnitId { get; set; }
        public InventoryUnit Unit { get; set; }

        /// <summary>Shown as low stock when the quantity on hand (all stores) falls to this or below. 0 = no alert.</summary>
        [Display(Name = "Re-order Level")]
        public decimal ReorderLevel { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
