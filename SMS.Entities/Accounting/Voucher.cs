using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Accounting
{
    /// <summary>
    /// A posted, balanced accounting entry (Finance › Accounts › Vouchers). Vouchers are never deleted:
    /// a wrong one is cancelled (kept for the audit trail, ignored by the ledger and trial balance).
    /// </summary>
    public class Voucher : CommonProps
    {
        /// <summary>RV-2026-00001 / PV-… / JV-… / CV-…, unique.</summary>
        [Required, StringLength(30), Display(Name = "Voucher No")]
        public string VoucherNo { get; set; }

        [Display(Name = "Voucher Type")]
        public VoucherType VoucherType { get; set; }

        [Display(Name = "Date")]
        public DateTime VoucherDate { get; set; }

        [StringLength(500), Display(Name = "Narration")]
        public string Narration { get; set; }

        [StringLength(100), Display(Name = "Reference")]
        public string Reference { get; set; }

        public VoucherSource Source { get; set; }

        /// <summary>Id of the owning record (StudentPayment / Expense) for non-manual vouchers.</summary>
        public int? SourceId { get; set; }

        /// <summary>Total of the debit side (= total of the credit side).</summary>
        public decimal Amount { get; set; }

        public bool IsCancelled { get; set; }

        public string CancelledBy { get; set; }

        public DateTime? CancelledAt { get; set; }

        [StringLength(300)]
        public string CancelReason { get; set; }

        public List<VoucherLine> Lines { get; set; } = new();
    }

    public class VoucherLine
    {
        public int Id { get; set; }

        public int VoucherId { get; set; }

        public Voucher Voucher { get; set; }

        public int AccountHeadId { get; set; }

        public AccountHead AccountHead { get; set; }

        public decimal Debit { get; set; }

        public decimal Credit { get; set; }

        [StringLength(300)]
        public string Note { get; set; }
    }
}
