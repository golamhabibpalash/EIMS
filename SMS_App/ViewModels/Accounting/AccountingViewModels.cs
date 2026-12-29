using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities;
using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace SMS_App.ViewModels.Accounting
{
    /// <summary>Money and dates the way every Accounts / Expenses screen shows them.</summary>
    public static class Money
    {
        public static string Format(decimal amount) => amount.ToString("#,##0.00", CultureInfo.InvariantCulture);

        /// <summary>Signed balance (debit positive) as "1,200.00 Dr" / "350.00 Cr" / "0.00".</summary>
        public static string DrCr(decimal signed) =>
            signed == 0 ? "0.00" : $"{Format(Math.Abs(signed))} {(signed > 0 ? "Dr" : "Cr")}";

        public static string Date(DateTime date) => date.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

        public static string Input(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

        public static string TypeLabel(AccountType type) => type switch
        {
            AccountType.Asset => "Assets",
            AccountType.Liability => "Liabilities",
            AccountType.Equity => "Capital / Equity",
            AccountType.Income => "Income",
            _ => "Expenses"
        };

        public static string VoucherLabel(VoucherType type) => type switch
        {
            VoucherType.Receipt => "Receipt",
            VoucherType.Payment => "Payment",
            VoucherType.Contra => "Contra",
            _ => "Journal"
        };

        public static string SourceLabel(VoucherSource source) => source switch
        {
            VoucherSource.FeeCollection => "Fee collection",
            VoucherSource.Expense => "Expense",
            VoucherSource.InventoryPurchase => "Inventory purchase",
            VoucherSource.InventorySupplierPayment => "Supplier payment",
            VoucherSource.Donation => "Donation",
            _ => "Manual"
        };
    }

    // ---- Chart of accounts ------------------------------------------------------------------

    public class ChartVM
    {
        public List<AccountHead> Accounts { get; set; } = new();
        public Dictionary<int, decimal> Balances { get; set; } = new();
        public AccountingSetting Settings { get; set; }
        public string FeeCashName { get; set; }
        public string FeeIncomeName { get; set; }
        public bool CanManage { get; set; }
        public DateTime Today { get; set; }
    }

    public class AccountFormVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Enter the account code."), StringLength(20), Display(Name = "Code")]
        public string Code { get; set; }

        [Required(ErrorMessage = "Enter the account name."), StringLength(120), Display(Name = "Account Name")]
        public string Name { get; set; }

        [Display(Name = "Account Type")]
        public AccountType AccountType { get; set; } = AccountType.Expense;

        [Display(Name = "Cash / Bank Account")]
        public bool IsCashOrBank { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        [Range(0, 999999999999, ErrorMessage = "Enter the opening balance as a positive amount on the account's usual side."), Display(Name = "Opening Balance")]
        public decimal OpeningBalance { get; set; }

        public bool IsSystem { get; set; }
    }

    public class AccountingSettingsVM
    {
        [Display(Name = "Accounts Start Date")]
        public DateTime? StartDate { get; set; }

        [Display(Name = "Fees Received Into")]
        public int? FeeCashAccountId { get; set; }

        [Display(Name = "Fee Income Account")]
        public int? FeeIncomeAccountId { get; set; }

        public SelectList CashAccounts { get; set; }
        public SelectList IncomeAccounts { get; set; }
    }

    // ---- Vouchers ---------------------------------------------------------------------------

    public class VoucherIndexVM
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public VoucherType? Type { get; set; }
        public VoucherSource? Source { get; set; }
        public string Search { get; set; }
        public List<VoucherListItem> Vouchers { get; set; } = new();
        public bool CanCreate { get; set; }
        public bool BooksStarted { get; set; }
    }

    public class VoucherFormVM
    {
        public int Id { get; set; }
        public string VoucherNo { get; set; }

        [Display(Name = "Voucher Type")]
        public VoucherType VoucherType { get; set; } = VoucherType.Payment;

        [Display(Name = "Date")]
        public DateTime VoucherDate { get; set; }

        [StringLength(500), Display(Name = "Narration")]
        public string Narration { get; set; }

        [StringLength(100), Display(Name = "Reference")]
        public string Reference { get; set; }

        public List<VoucherLineInput> Lines { get; set; } = new();

        public List<AccountHead> Accounts { get; set; } = new();
    }

    public class VoucherDetailsVM
    {
        public Voucher Voucher { get; set; }
        public bool CanEdit { get; set; }
        public bool CanCancel { get; set; }
        /// <summary>The expense the voucher belongs to, for the "open expense" link.</summary>
        public int? ExpenseId { get; set; }
        /// <summary>The inventory purchase / supplier payment this voucher was posted from.</summary>
        public int? InventoryDocumentId { get; set; }
    }

    // ---- Reports ----------------------------------------------------------------------------

    public class LedgerVM
    {
        public int? AccountId { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public List<AccountHead> Accounts { get; set; } = new();
        public LedgerReport Report { get; set; }
    }

    public class TrialBalanceVM
    {
        public DateTime AsOf { get; set; }
        public bool IncludeZero { get; set; }
        public TrialBalanceReport Report { get; set; }
    }

    // ---- Expenses ---------------------------------------------------------------------------

    public class ExpenseFormVM
    {
        public int Id { get; set; }

        [Display(Name = "Date")]
        public DateTime ExpenseDate { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose the expense type."), Display(Name = "Expense Type")]
        public int ExpenseTypeId { get; set; }

        [Range(0.01, 999999999999, ErrorMessage = "Enter an amount greater than zero."), Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Choose the cash or bank account the money was paid from."), Display(Name = "Paid From")]
        public int PaidFromAccountId { get; set; }

        [StringLength(150), Display(Name = "Paid To")]
        public string PaidTo { get; set; }

        [StringLength(500), Display(Name = "Description")]
        public string Description { get; set; }

        [StringLength(100), Display(Name = "Reference / Bill No")]
        public string ReferenceNo { get; set; }

        public string VoucherNo { get; set; }
        public int? VoucherId { get; set; }

        public SelectList ExpenseTypes { get; set; }
        public SelectList PaidFromAccounts { get; set; }
    }

    public class ExpenseIndexVM
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int? ExpenseTypeId { get; set; }
        public string Search { get; set; }
        public List<ExpenseListItem> Expenses { get; set; } = new();
        public SelectList FilterTypes { get; set; }
        public ExpenseFormVM Form { get; set; }
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class ExpenseTypeFormVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Enter the expense type name."), StringLength(100), Display(Name = "Expense Type")]
        public string ExpenseTypeName { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        /// <summary>0 = create an expense account with the same name.</summary>
        [Display(Name = "Expense Account")]
        public int AccountHeadId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    public class ExpenseTypeIndexVM
    {
        public List<ExpenseType> ExpenseTypes { get; set; } = new();
        public ExpenseTypeFormVM Form { get; set; } = new();
        public SelectList ExpenseAccounts { get; set; }
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }
}
