using SMS.Entities.Accounting;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Donations
{
    /// <summary>
    /// What a donation is given for (General, Zakat, Building fund …), set up under Finance › Donations › Setup.
    /// Each fund is booked to its own income account in the chart of accounts.
    /// </summary>
    public class DonationFund : CommonProps
    {
        [Required, StringLength(100), Display(Name = "Fund / Purpose")]
        public string Name { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        /// <summary>The income account donations to this fund are credited to.</summary>
        [Display(Name = "Income Account")]
        public int AccountHeadId { get; set; }

        public AccountHead AccountHead { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
