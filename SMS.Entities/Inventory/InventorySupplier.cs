using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Who the school buys stock from.
    /// </summary>
    public class InventorySupplier : CommonProps
    {
        [Required, StringLength(150), Display(Name = "Supplier Name")]
        public string Name { get; set; }

        [StringLength(100), Display(Name = "Contact Person")]
        public string ContactPerson { get; set; }

        [StringLength(30), Display(Name = "Phone")]
        public string Phone { get; set; }

        [StringLength(100), Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(300), Display(Name = "Address")]
        public string Address { get; set; }

        /// <summary>What the school already owed this supplier when inventory started.</summary>
        [Display(Name = "Opening Due")]
        public decimal OpeningDue { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
