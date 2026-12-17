using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// How an item is counted: pcs, box, ream, kg, litre, …
    /// </summary>
    public class InventoryUnit : CommonProps
    {
        [Required, StringLength(30), Display(Name = "Unit")]
        public string Name { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
