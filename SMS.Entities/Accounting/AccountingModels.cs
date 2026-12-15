using System;
using System.Collections.Generic;

namespace SMS.Entities.Accounting
{
    /// <summary>Debit and credit totals of one account's posted (not cancelled) voucher lines.</summary>
    public class AccountTotals
    {
        public int AccountHeadId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }

    /// <summary>One posted voucher line as the ledger shows it.</summary>
    public class LedgerMovement
    {
        public int VoucherId { get; set; }
        public string VoucherNo { get; set; }
        public VoucherType VoucherType { get; set; }
        public DateTime VoucherDate { get; set; }
        public string Narration { get; set; }
        public string Note { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }

    /// <summary>A row of the voucher list.</summary>
    public class VoucherListItem
    {
        public int Id { get; set; }
        public string VoucherNo { get; set; }
        public VoucherType VoucherType { get; set; }
        public DateTime VoucherDate { get; set; }
        public string Narration { get; set; }
        public string Reference { get; set; }
        public VoucherSource Source { get; set; }
        public decimal Amount { get; set; }
        public bool IsCancelled { get; set; }
    }

    public class VoucherFilter
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public VoucherType? Type { get; set; }
        public VoucherSource? Source { get; set; }
        public string Search { get; set; }
        public bool IncludeCancelled { get; set; } = true;
        public int Take { get; set; } = 500;
    }

    /// <summary>A fee payment as the books need it.</summary>
    public class FeePaymentPosting
    {
        public int PaymentId { get; set; }
        public DateTime PaidDate { get; set; }
        public decimal Amount { get; set; }
        public string ReceiptNo { get; set; }
        public string StudentName { get; set; }
        public string UniqueId { get; set; }
    }

    /// <summary>A line someone typed on the voucher form (or a posting built in code).</summary>
    public class VoucherLineInput
    {
        public int AccountHeadId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public string Note { get; set; }
    }

    public class VoucherInput
    {
        public VoucherType VoucherType { get; set; }
        public DateTime VoucherDate { get; set; }
        public string Narration { get; set; }
        public string Reference { get; set; }
        public List<VoucherLineInput> Lines { get; set; } = new();
    }

    public class ExpenseListItem
    {
        public int Id { get; set; }
        public DateTime ExpenseDate { get; set; }
        public string ExpenseTypeName { get; set; }
        public decimal Amount { get; set; }
        public string PaidFromName { get; set; }
        public string PaidTo { get; set; }
        public string Description { get; set; }
        public string ReferenceNo { get; set; }
        public int? VoucherId { get; set; }
        public string VoucherNo { get; set; }
    }

    public class ExpenseFilter
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? ExpenseTypeId { get; set; }
        public string Search { get; set; }
    }

    /// <summary>The outcome of a write: Ok, or the (English) reason it was refused, shown to the user translated.</summary>
    public class AccountingResult
    {
        public bool Ok { get; init; }
        public string Error { get; init; }
        public int Id { get; init; }

        public static AccountingResult Success(int id = 0) => new() { Ok = true, Id = id };
        public static AccountingResult Fail(string error) => new() { Ok = false, Error = error };
    }

    /// <summary>What a fee-collection sync did.</summary>
    public class FeeSyncResult
    {
        public int Posted { get; set; }
        public int Updated { get; set; }
        public int Cancelled { get; set; }
        public bool Enabled { get; set; }
        public int Total => Posted + Updated + Cancelled;
    }

    public class LedgerRow
    {
        public LedgerMovement Movement { get; set; }
        /// <summary>Running balance after this line, debit positive.</summary>
        public decimal Balance { get; set; }
    }

    public class LedgerReport
    {
        public AccountHead Account { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        /// <summary>Balance before <see cref="From"/>, debit positive (includes the account's opening balance).</summary>
        public decimal Opening { get; set; }
        public List<LedgerRow> Rows { get; set; } = new();
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal Closing { get; set; }
    }

    public class TrialBalanceRow
    {
        public AccountHead Account { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
    }

    public class TrialBalanceReport
    {
        public DateTime AsOf { get; set; }
        public List<TrialBalanceRow> Rows { get; set; } = new();
        public decimal TotalDebit { get; set; }
        public decimal TotalCredit { get; set; }
        /// <summary>Debit minus credit. Vouchers always balance, so anything here comes from opening balances that do not.</summary>
        public decimal Difference => TotalDebit - TotalCredit;
    }
}
