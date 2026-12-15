using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Accounting
{
    /// <summary>
    /// The school's accounting switches (one row). Until <see cref="StartDate"/> is set, fee
    /// collections are not posted to the books, so nothing changes for a school that does not use accounts.
    /// </summary>
    public class AccountingSetting : CommonProps
    {
        /// <summary>The day the books start. Fee payments on or after it are posted automatically; opening balances are as of this day.</summary>
        [Display(Name = "Accounts Start Date")]
        public DateTime? StartDate { get; set; }

        /// <summary>Where collected fees are received (normally Cash in Hand).</summary>
        [Display(Name = "Fees Received Into")]
        public int? FeeCashAccountId { get; set; }

        /// <summary>The income account fee collections are credited to (normally Student Fees).</summary>
        [Display(Name = "Fee Income Account")]
        public int? FeeIncomeAccountId { get; set; }
    }
}
