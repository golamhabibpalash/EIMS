using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A place stock is kept (Main Store, Lab Store, …). Most schools have one.
    /// </summary>
    public class InventoryStore : CommonProps
    {
        [Required, StringLength(100), Display(Name = "Store Name")]
        public string Name { get; set; }

        [StringLength(200), Display(Name = "Location")]
        public string Location { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
