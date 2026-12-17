using SMS.Entities;
using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>
    /// Finance › Accounts and Finance › Expenses: the chart of accounts, vouchers, ledger, trial
    /// balance, expense types and expenses, plus automatic posting of fee collections.
    /// Writes return an <see cref="AccountingResult"/> whose Error is an English key for the screen to translate.
    /// </summary>
    public interface IAccountingManager
    {
        // Chart of accounts
        Task<List<AccountHead>> GetAccountsAsync();
        Task<AccountHead> GetAccountAsync(int id);
        /// <summary>Balance per account up to and including <paramref name="upTo"/>, debit positive, opening balances included.</summary>
        Task<Dictionary<int, decimal>> GetBalancesAsync(DateTime upTo);
        Task<string> SuggestAccountCodeAsync(AccountType type);
        Task<AccountingResult> SaveAccountAsync(AccountHead input, string user);
        Task<AccountingResult> DeleteAccountAsync(int id);

        // Settings
        Task<AccountingSetting> GetSettingsAsync();
        Task<AccountingResult> SaveSettingsAsync(DateTime? startDate, int? feeCashAccountId, int? feeIncomeAccountId, string user);

        // Vouchers
        Task<List<VoucherListItem>> SearchVouchersAsync(VoucherFilter filter);
        Task<Voucher> GetVoucherAsync(int id);
        Task<AccountingResult> CreateVoucherAsync(VoucherInput input, string user);
        Task<AccountingResult> UpdateVoucherAsync(int id, VoucherInput input, string user);
        Task<AccountingResult> CancelVoucherAsync(int id, string reason, string user);

        /// <summary>
        /// Brings the books in step with fee collections since the accounts start date: posts a receipt
        /// voucher for each new payment, corrects changed ones and cancels those of deleted payments.
        /// Idempotent; does nothing until a start date is set. Pass <paramref name="paymentId"/> to sync one payment.
        /// </summary>
        Task<FeeSyncResult> SyncFeeCollectionsAsync(string user, int? paymentId = null);

        // Reports
        Task<LedgerReport> GetLedgerAsync(int accountId, DateTime from, DateTime to);
        Task<TrialBalanceReport> GetTrialBalanceAsync(DateTime asOf, bool includeZero = false);

        // Expense types
        Task<List<ExpenseType>> GetExpenseTypesAsync();
        Task<ExpenseType> GetExpenseTypeAsync(int id);
        /// <summary>Creates or updates a type. With no expense account chosen, an expense account of the same name is created.</summary>
        Task<AccountingResult> SaveExpenseTypeAsync(ExpenseType input, string user);
        Task<AccountingResult> DeleteExpenseTypeAsync(int id);

        // Expenses
        Task<List<ExpenseListItem>> SearchExpensesAsync(ExpenseFilter filter);
        Task<Expense> GetExpenseAsync(int id);
        /// <summary>Saves an expense and its payment voucher together.</summary>
        Task<AccountingResult> SaveExpenseAsync(Expense input, string user);
        /// <summary>Deletes an expense; its voucher is kept, cancelled.</summary>
        Task<AccountingResult> DeleteExpenseAsync(int id, string user);

        // Vouchers owned by another module's record (e.g. an inventory purchase)
        /// <summary>
        /// Posts or updates the payment voucher owned by <paramref name="source"/> / <paramref name="sourceId"/>:
        /// debit <paramref name="debitAccountId"/>, credit the cash / bank it was paid from. A no-op
        /// (Success with Id 0) until the accounts start date is set or for a date before it.
        /// </summary>
        Task<AccountingResult> PostSourcePaymentAsync(VoucherSource source, int sourceId, DateTime date, decimal amount,
            int debitAccountId, int paidFromAccountId, string narration, string reference, string user);
        /// <summary>Cancels the voucher owned by the record, if there is one.</summary>
        Task<AccountingResult> CancelSourceVoucherAsync(VoucherSource source, int sourceId, string reason, string user);
    }
}
