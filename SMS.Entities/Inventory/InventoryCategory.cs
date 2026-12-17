using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A group of items (Stationery, Cleaning, Laboratory, …).
    /// </summary>
    public class InventoryCategory : CommonProps
    {
        [Required, StringLength(100), Display(Name = "Category")]
        public string Name { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
