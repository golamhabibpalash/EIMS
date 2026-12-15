using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.Accounting;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Accounting;
using Xunit;

namespace SMS.Tests.Accounting
{
    /// <summary>Finance › Accounts / Expenses: balanced vouchers, numbering, ledger, trial balance, fee posting, expenses.</summary>
    public class AccountingTests
    {
        private const int Cash = 1, Bank = 2, Capital = 3, Fees = 4, Rent = 5, Payable = 6, Inactive = 7;
        private const string User = "tester";

        private readonly ApplicationDbContext _db;
        private readonly AccountingManager _manager;

        public AccountingTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

            _db.AccountHeads.AddRange(
                Account(Cash, "1001", "Cash in Hand", AccountType.Asset, cash: true, key: "CASH"),
                Account(Bank, "1002", "Bank Account", AccountType.Asset, cash: true),
                Account(Capital, "3001", "Capital Fund", AccountType.Equity, key: "CAPITAL"),
                Account(Fees, "4001", "Student Fees", AccountType.Income, key: "FEE_INCOME"),
                Account(Rent, "5002", "Rent", AccountType.Expense),
                Account(Payable, "2001", "Accounts Payable", AccountType.Liability),
                Account(Inactive, "5098", "Old account", AccountType.Expense, active: false));
            _db.AccountingSettings.Add(new AccountingSetting { Id = 1, FeeCashAccountId = Cash, FeeIncomeAccountId = Fees });
            _db.ExpenseTypes.Add(new ExpenseType { Id = 1, ExpenseTypeName = "Rent", AccountHeadId = Rent, IsActive = true });
            _db.Student.Add(new Student { Id = 1, Name = "Amina", UniqueId = "1001", ClassRoll = 1, AcademicClassId = 1, AcademicSessionId = 1, Status = true });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            _manager = new AccountingManager(new AccountingRepository(_db));
        }

        private static AccountHead Account(int id, string code, string name, AccountType type, bool cash = false, string key = null, bool active = true) =>
            new() { Id = id, Code = code, Name = name, AccountType = type, IsCashOrBank = cash, SystemKey = key, IsActive = active };

        private static VoucherInput Voucher(VoucherType type, DateTime date, params (int Account, decimal Debit, decimal Credit)[] lines) => new()
        {
            VoucherType = type,
            VoucherDate = date,
            Narration = "test",
            Lines = lines.Select(l => new VoucherLineInput { AccountHeadId = l.Account, Debit = l.Debit, Credit = l.Credit }).ToList()
        };

        private static readonly Dictionary<int, AccountHead> Chart = new()
        {
            [Cash] = Account(Cash, "1001", "Cash", AccountType.Asset, cash: true),
            [Rent] = Account(Rent, "5002", "Rent", AccountType.Expense),
            [Fees] = Account(Fees, "4001", "Fees", AccountType.Income),
            [Bank] = Account(Bank, "1002", "Bank", AccountType.Asset, cash: true),
            [Inactive] = Account(Inactive, "5098", "Old", AccountType.Expense, active: false),
        };

        // ---- Rules ---------------------------------------------------------------------

        [Fact]
        public void A_voucher_must_balance()
        {
            var (_, error) = AccountingRules.Validate(Voucher(VoucherType.Journal, new DateTime(2026, 1, 5), (Rent, 100, 0), (Cash, 0, 90)), Chart);
            Assert.Equal("Total debit and total credit must be equal.", error);
        }

        [Fact]
        public void Blank_rows_are_ignored_and_amounts_are_rounded_to_paisa()
        {
            var (lines, error) = AccountingRules.Validate(Voucher(VoucherType.Payment, new DateTime(2026, 1, 5),
                (Rent, 100.004m, 0), (0, 0, 0), (Cash, 0, 100m)), Chart);
            Assert.Null(error);
            Assert.Equal(2, lines.Count);
            Assert.Equal(100m, lines[0].Debit);
        }

        [Theory]
        [InlineData(VoucherType.Receipt, "A receipt voucher must debit a cash or bank account (where the money came in).")]
        [InlineData(VoucherType.Payment, "A payment voucher must credit a cash or bank account (where the money went out from).")]
        [InlineData(VoucherType.Contra, "A contra voucher moves money between cash and bank accounts only.")]
        public void Receipt_payment_and_contra_vouchers_must_touch_cash_or_bank_the_right_way(VoucherType type, string expected)
        {
            // Debit rent, credit fees: no cash anywhere.
            var (_, error) = AccountingRules.Validate(Voucher(type, new DateTime(2026, 1, 5), (Rent, 50, 0), (Fees, 0, 50)), Chart);
            Assert.Equal(expected, error);
        }

        [Fact]
        public void A_line_cannot_have_both_debit_and_credit_or_use_an_inactive_account()
        {
            Assert.Equal("A line can have a debit or a credit, not both.",
                AccountingRules.Validate(Voucher(VoucherType.Journal, new DateTime(2026, 1, 5), (Rent, 50, 50), (Cash, 0, 0)), Chart).Error);
            Assert.Equal("An account on the voucher is inactive.",
                AccountingRules.Validate(Voucher(VoucherType.Journal, new DateTime(2026, 1, 5), (Inactive, 50, 0), (Cash, 0, 50)), Chart).Error);
        }

        [Theory]
        [InlineData("RV-2026-", null, "RV-2026-00001")]
        [InlineData("RV-2026-", "RV-2026-00041", "RV-2026-00042")]
        [InlineData("RV-2026-", "RV-2026-99999", "RV-2026-100000")]
        public void Voucher_numbers_run_per_type_and_year(string prefix, string last, string expected) =>
            Assert.Equal(expected, AccountingRules.NextNumber(prefix, last));

        [Theory]
        [InlineData(AccountType.Expense, null, "5001")]
        [InlineData(AccountType.Expense, "5099", "5100")]
        [InlineData(AccountType.Asset, "1002", "1003")]
        public void New_account_codes_follow_the_type_series(AccountType type, string max, string expected) =>
            Assert.Equal(expected, AccountingRules.NextAccountCode(type, max));

        // ---- Vouchers, ledger, trial balance -------------------------------------------

        [Fact]
        public async Task Vouchers_get_sequential_numbers_and_feed_the_ledger_with_a_running_balance()
        {
            Assert.True((await _manager.CreateVoucherAsync(Voucher(VoucherType.Receipt, new DateTime(2026, 1, 3), (Cash, 1000, 0), (Capital, 0, 1000)), User)).Ok);
            Assert.True((await _manager.CreateVoucherAsync(Voucher(VoucherType.Payment, new DateTime(2026, 1, 10), (Rent, 300, 0), (Cash, 0, 300)), User)).Ok);
            Assert.True((await _manager.CreateVoucherAsync(Voucher(VoucherType.Payment, new DateTime(2026, 2, 1), (Rent, 200, 0), (Cash, 0, 200)), User)).Ok);

            var numbers = (await _manager.SearchVouchersAsync(new VoucherFilter())).Select(v => v.VoucherNo).OrderBy(n => n).ToList();
            Assert.Equal(new[] { "PV-2026-00001", "PV-2026-00002", "RV-2026-00001" }, numbers);

            var ledger = await _manager.GetLedgerAsync(Cash, new DateTime(2026, 1, 5), new DateTime(2026, 1, 31));
            Assert.Equal(1000m, ledger.Opening);
            Assert.Single(ledger.Rows);
            Assert.Equal(700m, ledger.Rows[0].Balance);
            Assert.Equal(700m, ledger.Closing);
        }

        [Fact]
        public async Task The_trial_balance_balances_and_ignores_cancelled_vouchers()
        {
            await _manager.CreateVoucherAsync(Voucher(VoucherType.Receipt, new DateTime(2026, 1, 3), (Cash, 1000, 0), (Capital, 0, 1000)), User);
            var wrong = await _manager.CreateVoucherAsync(Voucher(VoucherType.Payment, new DateTime(2026, 1, 4), (Rent, 999, 0), (Cash, 0, 999)), User);
            await _manager.CreateVoucherAsync(Voucher(VoucherType.Payment, new DateTime(2026, 1, 5), (Rent, 250, 0), (Cash, 0, 250)), User);
            Assert.True((await _manager.CancelVoucherAsync(wrong.Id, "typo", User)).Ok);

            var tb = await _manager.GetTrialBalanceAsync(new DateTime(2026, 12, 31));
            Assert.Equal(tb.TotalDebit, tb.TotalCredit);
            Assert.Equal(1000m, tb.TotalDebit);
            Assert.Equal(750m, tb.Rows.Single(r => r.Account.Id == Cash).Debit);
            Assert.Equal(250m, tb.Rows.Single(r => r.Account.Id == Rent).Debit);
            Assert.Equal(1000m, tb.Rows.Single(r => r.Account.Id == Capital).Credit);
        }

        [Fact]
        public async Task Opening_balances_count_on_the_accounts_normal_side()
        {
            var cash = await _manager.GetAccountAsync(Cash);
            cash.OpeningBalance = 500;
            Assert.True((await _manager.SaveAccountAsync(cash, User)).Ok);
            var capital = await _manager.GetAccountAsync(Capital);
            capital.OpeningBalance = 500;
            Assert.True((await _manager.SaveAccountAsync(capital, User)).Ok);

            var tb = await _manager.GetTrialBalanceAsync(new DateTime(2026, 12, 31));
            Assert.Equal(500m, tb.Rows.Single(r => r.Account.Id == Cash).Debit);
            Assert.Equal(500m, tb.Rows.Single(r => r.Account.Id == Capital).Credit);
            Assert.Equal(0m, tb.Difference);
        }

        [Fact]
        public async Task An_account_with_entries_cannot_be_deleted_or_change_type()
        {
            await _manager.CreateVoucherAsync(Voucher(VoucherType.Payment, new DateTime(2026, 1, 5), (Rent, 10, 0), (Cash, 0, 10)), User);
            Assert.False((await _manager.DeleteAccountAsync(Rent)).Ok);
            var rent = await _manager.GetAccountAsync(Rent);
            rent.AccountType = AccountType.Liability;
            Assert.Equal("This account already has entries, so its type cannot be changed.", (await _manager.SaveAccountAsync(rent, User)).Error);
            Assert.False((await _manager.DeleteAccountAsync(Cash)).Ok); // built-in
            Assert.True((await _manager.DeleteAccountAsync(Payable)).Ok);
        }

        [Fact]
        public async Task Automatic_vouchers_cannot_be_edited_or_cancelled_by_hand()
        {
            var saved = await _manager.SaveExpenseAsync(new Expense { ExpenseDate = new DateTime(2026, 3, 1), ExpenseTypeId = 1, Amount = 50, PaidFromAccountId = Cash }, User);
            var voucherId = (await _manager.GetExpenseAsync(saved.Id)).VoucherId.Value;
            Assert.False((await _manager.CancelVoucherAsync(voucherId, "x", User)).Ok);
            Assert.False((await _manager.UpdateVoucherAsync(voucherId, Voucher(VoucherType.Payment, new DateTime(2026, 3, 1), (Rent, 60, 0), (Cash, 0, 60)), User)).Ok);
        }

        // ---- Fee collections -----------------------------------------------------------

        private void Payment(int id, DateTime date, double amount, string receipt)
        {
            _db.StudentPayment.Add(new StudentPayment { Id = id, StudentId = 1, PaidDate = date, TotalPayment = amount, ReceiptNo = receipt, UniqueId = "1001" });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();
        }

        private async Task SetStart(DateTime? start) =>
            Assert.True((await _manager.SaveSettingsAsync(start, Cash, Fees, User)).Ok);

        [Fact]
        public async Task Fee_collections_are_not_posted_until_a_start_date_is_set()
        {
            Payment(1, new DateTime(2026, 1, 10), 500, "R1");
            var result = await _manager.SyncFeeCollectionsAsync(User);
            Assert.False(result.Enabled);
            Assert.Empty(await _manager.SearchVouchersAsync(new VoucherFilter()));
        }

        [Fact]
        public async Task Fee_collections_since_the_start_date_are_posted_once_and_follow_edits_and_deletes()
        {
            Payment(1, new DateTime(2025, 12, 20), 999, "OLD"); // before the books start
            Payment(2, new DateTime(2026, 1, 10), 500, "R2");
            Payment(3, new DateTime(2026, 1, 11), 300.5, "R3");
            await SetStart(new DateTime(2026, 1, 1));

            var first = await _manager.SyncFeeCollectionsAsync(User);
            Assert.Equal(2, first.Posted);
            var again = await _manager.SyncFeeCollectionsAsync(User);
            Assert.Equal(0, again.Total); // idempotent

            var cash = await _manager.GetLedgerAsync(Cash, new DateTime(2026, 1, 1), new DateTime(2026, 1, 31));
            Assert.Equal(800.5m, cash.Closing);

            // The payment is corrected, then another one is deleted.
            var p2 = _db.StudentPayment.AsTracking().Single(p => p.Id == 2);
            p2.TotalPayment = 450;
            _db.StudentPayment.Remove(_db.StudentPayment.AsTracking().Single(p => p.Id == 3));
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            var sync = await _manager.SyncFeeCollectionsAsync(User);
            Assert.Equal(1, sync.Updated);
            Assert.Equal(1, sync.Cancelled);

            var tb = await _manager.GetTrialBalanceAsync(new DateTime(2026, 12, 31));
            Assert.Equal(450m, tb.Rows.Single(r => r.Account.Id == Cash).Debit);
            Assert.Equal(450m, tb.Rows.Single(r => r.Account.Id == Fees).Credit);
        }

        [Fact]
        public async Task Syncing_one_payment_leaves_the_others_alone()
        {
            Payment(2, new DateTime(2026, 1, 10), 500, "R2");
            Payment(3, new DateTime(2026, 1, 11), 300, "R3");
            await SetStart(new DateTime(2026, 1, 1));

            var one = await _manager.SyncFeeCollectionsAsync(User, paymentId: 3);
            Assert.Equal(1, one.Posted);
            var vouchers = await _manager.SearchVouchersAsync(new VoucherFilter());
            Assert.Equal("R3", Assert.Single(vouchers).Reference);
        }

        // ---- Expenses ------------------------------------------------------------------

        [Fact]
        public async Task An_expense_posts_a_payment_voucher_that_follows_edits_and_is_cancelled_on_delete()
        {
            var saved = await _manager.SaveExpenseAsync(new Expense
            {
                ExpenseDate = new DateTime(2026, 2, 3), ExpenseTypeId = 1, Amount = 1200, PaidFromAccountId = Cash, PaidTo = "Landlord"
            }, User);
            Assert.True(saved.Ok, saved.Error);

            var expense = await _manager.GetExpenseAsync(saved.Id);
            var voucher = await _manager.GetVoucherAsync(expense.VoucherId.Value);
            Assert.Equal(VoucherType.Payment, voucher.VoucherType);
            Assert.Equal(VoucherSource.Expense, voucher.Source);
            Assert.Equal(1200m, voucher.Lines.Single(l => l.AccountHeadId == Rent).Debit);
            Assert.Equal(1200m, voucher.Lines.Single(l => l.AccountHeadId == Cash).Credit);

            expense.Amount = 1500;
            expense.PaidFromAccountId = Bank;
            Assert.True((await _manager.SaveExpenseAsync(expense, User)).Ok);
            voucher = await _manager.GetVoucherAsync(expense.VoucherId.Value);
            Assert.Equal(2, voucher.Lines.Count);
            Assert.Equal(1500m, voucher.Lines.Single(l => l.AccountHeadId == Bank).Credit);
            Assert.Equal(1, _db.Vouchers.Count());

            Assert.True((await _manager.DeleteExpenseAsync(expense.Id, User)).Ok);
            Assert.True((await _manager.GetVoucherAsync(voucher.Id)).IsCancelled);
            Assert.Empty((await _manager.GetTrialBalanceAsync(new DateTime(2026, 12, 31))).Rows);
        }

        [Fact]
        public async Task An_expense_must_be_paid_from_cash_or_bank()
        {
            var result = await _manager.SaveExpenseAsync(new Expense { ExpenseDate = new DateTime(2026, 2, 3), ExpenseTypeId = 1, Amount = 10, PaidFromAccountId = Payable }, User);
            Assert.Equal("Choose the cash or bank account the money was paid from.", result.Error);
        }

        [Fact]
        public async Task A_new_expense_type_without_an_account_gets_its_own_expense_account()
        {
            var result = await _manager.SaveExpenseTypeAsync(new ExpenseType { ExpenseTypeName = "Sports Day" }, User);
            Assert.True(result.Ok, result.Error);
            var type = await _manager.GetExpenseTypeAsync(result.Id);
            Assert.Equal("Sports Day", type.AccountHead.Name);
            Assert.Equal(AccountType.Expense, type.AccountHead.AccountType);
            Assert.Equal("5099", type.AccountHead.Code); // after 5002 and 5098

            Assert.False((await _manager.SaveExpenseTypeAsync(new ExpenseType { ExpenseTypeName = "sports day" }, User)).Ok);
        }

        [Fact]
        public async Task An_expense_type_in_use_cannot_be_deleted()
        {
            await _manager.SaveExpenseAsync(new Expense { ExpenseDate = new DateTime(2026, 2, 3), ExpenseTypeId = 1, Amount = 10, PaidFromAccountId = Cash }, User);
            Assert.False((await _manager.DeleteExpenseTypeAsync(1)).Ok);
        }
    }
}
