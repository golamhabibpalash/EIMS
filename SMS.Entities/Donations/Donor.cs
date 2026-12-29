using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Donations
{
    public enum DonorType
    {
        Individual = 1,
        Organization = 2
    }

    /// <summary>
    /// A person or organization that gives to the institute (Finance › Donations › Donors).
    /// Schema: Resources/sql/Donations_*.sql (auto-applied by SchemaBootstrapper).
    /// </summary>
    public class Donor : CommonProps
    {
        /// <summary>D-00001 …, given on save, unique.</summary>
        [Required, StringLength(20), Display(Name = "Donor ID")]
        public string Code { get; set; }

        [Required, StringLength(150), Display(Name = "Donor Name")]
        public string Name { get; set; }

        [StringLength(150), Display(Name = "Donor Name (Bangla)")]
        public string NameBangla { get; set; }

        [Display(Name = "Donor Type")]
        public DonorType DonorType { get; set; } = DonorType.Individual;

        /// <summary>For an organization: the person the school deals with.</summary>
        [StringLength(150), Display(Name = "Contact Person")]
        public string ContactPerson { get; set; }

        [StringLength(20), Display(Name = "Phone")]
        public string Phone { get; set; }

        [StringLength(150), Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(300), Display(Name = "Address")]
        public string Address { get; set; }

        /// <summary>When the donor started giving (can be long before the software was used).</summary>
        [Display(Name = "Donor Since")]
        public DateTime? DonorSince { get; set; }

        /// <summary>What an existing donor gave before donations were recorded here. Shown on the donor's profile only, never posted to the books.</summary>
        [Display(Name = "Given Before (not in books)")]
        public decimal PriorDonations { get; set; }

        [StringLength(500), Display(Name = "Note")]
        public string Note { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
