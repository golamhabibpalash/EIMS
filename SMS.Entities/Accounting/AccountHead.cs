using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Accounting
{
    /// <summary>
    /// One account in the chart of accounts (Finance › Accounts › Chart).
    /// Schema: Resources/sql/Accounting_*.sql (auto-applied by SchemaBootstrapper).
    /// </summary>
    public class AccountHead : CommonProps
    {
        [Required, StringLength(20), Display(Name = "Code")]
        public string Code { get; set; }

        [Required, StringLength(120), Display(Name = "Account Name")]
        public string Name { get; set; }

        [Display(Name = "Account Type")]
        public AccountType AccountType { get; set; }

        /// <summary>Cash in hand or a bank account: money can be received into / paid from it.</summary>
        [Display(Name = "Cash / Bank Account")]
        public bool IsCashOrBank { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        /// <summary>Set on the seeded accounts the system posts to by itself (e.g. CASH, FEE_INCOME); those cannot be deleted.</summary>
        [StringLength(40)]
        public string SystemKey { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        /// <summary>Balance on the accounts start date, on the account's normal side (debit for assets/expenses, credit for the rest).</summary>
        [Display(Name = "Opening Balance")]
        public decimal OpeningBalance { get; set; }
    }
}
