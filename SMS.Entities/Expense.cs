using SMS.Entities.Accounting;
using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities
{
    /// <summary>
    /// One spending record (Finance › Expenses). Saving it posts a Payment voucher
    /// (debit the type's expense account, credit the cash/bank account it was paid from).
    /// </summary>
    public class Expense : CommonProps
    {
        [Display(Name = "Date")]
        public DateTime ExpenseDate { get; set; }

        [Display(Name = "Expense Type")]
        public int ExpenseTypeId { get; set; }

        public ExpenseType ExpenseType { get; set; }

        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        /// <summary>Cash or bank account the money left from.</summary>
        [Display(Name = "Paid From")]
        public int PaidFromAccountId { get; set; }

        public AccountHead PaidFromAccount { get; set; }

        [StringLength(150), Display(Name = "Paid To")]
        public string PaidTo { get; set; }

        [StringLength(500), Display(Name = "Description")]
        public string Description { get; set; }

        [StringLength(100), Display(Name = "Reference / Bill No")]
        public string ReferenceNo { get; set; }

        /// <summary>The Payment voucher this expense posted.</summary>
        public int? VoucherId { get; set; }

        public Voucher Voucher { get; set; }
    }
}
