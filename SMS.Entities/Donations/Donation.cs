using SMS.Entities.Accounting;
using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Donations
{
    public enum DonationMethod
    {
        Cash = 1,
        Cheque = 2,
        BankTransfer = 3,
        MobileBanking = 4,
        Other = 9
    }

    /// <summary>
    /// One gift received (Finance › Donations). Saving it posts a Receipt voucher (debit the cash/bank
    /// account it was received into, credit the fund's income account). Never deleted: a wrong one is
    /// cancelled together with its voucher, and the receipt number stays used.
    /// </summary>
    public class Donation : CommonProps
    {
        /// <summary>DON-2026-00001 …, unique.</summary>
        [Required, StringLength(30), Display(Name = "Receipt No")]
        public string ReceiptNo { get; set; }

        [Display(Name = "Date")]
        public DateTime DonationDate { get; set; }

        [Display(Name = "Donor")]
        public int DonorId { get; set; }

        public Donor Donor { get; set; }

        [Display(Name = "Fund / Purpose")]
        public int DonationFundId { get; set; }

        public DonationFund DonationFund { get; set; }

        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "Received By")]
        public DonationMethod Method { get; set; } = DonationMethod.Cash;

        /// <summary>The cash or bank account the money went into.</summary>
        [Display(Name = "Received Into")]
        public int ReceivedIntoAccountId { get; set; }

        public AccountHead ReceivedIntoAccount { get; set; }

        /// <summary>Cheque no, bank / bKash transaction id.</summary>
        [StringLength(100), Display(Name = "Cheque / Transaction No")]
        public string ReferenceNo { get; set; }

        [StringLength(500), Display(Name = "Note")]
        public string Note { get; set; }

        /// <summary>The Receipt voucher this donation posted.</summary>
        public int? VoucherId { get; set; }

        public Voucher Voucher { get; set; }

        public bool IsCancelled { get; set; }

        public string CancelledBy { get; set; }

        public DateTime? CancelledAt { get; set; }

        [StringLength(300)]
        public string CancelReason { get; set; }
    }
}
