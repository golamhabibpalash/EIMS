using SMS.DAL.Contracts.Base;
using SMS.Entities;
using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>Data access for Finance › Accounts (chart, vouchers, ledger, trial balance) and Finance › Expenses.</summary>
    public partial interface IAccountingRepository : IRepository<AccountHead>
    {
        // Chart of accounts
        Task<List<AccountHead>> GetAccountsAsync();
        Task<AccountHead> GetAccountForUpdateAsync(int id);
        Task<bool> CodeExistsAsync(string code, int exceptId);
        Task<bool> AccountIsUsedAsync(int id);
        Task<string> GetMaxCodeAsync(AccountType type);
        void AddAccount(AccountHead account);

        // Settings
        Task<AccountingSetting> GetSettingsAsync();
        Task<AccountingSetting> GetSettingsForUpdateAsync();
        void AddSettings(AccountingSetting settings);

        // Vouchers
        Task<Voucher> GetVoucherAsync(int id);
        Task<Voucher> GetVoucherForUpdateAsync(int id);
        Task<List<VoucherListItem>> SearchVouchersAsync(VoucherFilter filter);
        Task<string> GetLastVoucherNoAsync(string prefix);
        void AddVoucher(Voucher voucher);
        void RemoveLines(IEnumerable<VoucherLine> lines);

        // Ledger / trial balance
        Task<List<AccountTotals>> GetTotalsAsync(DateTime? before, DateTime? upToInclusive, int? accountId = null);
        Task<List<LedgerMovement>> GetMovementsAsync(int accountId, DateTime from, DateTime toInclusive);

        // Fee collections
        Task<List<FeePaymentPosting>> GetFeePaymentsAsync(DateTime since, int? paymentId = null);
        Task<List<Voucher>> GetSourceVouchersForUpdateAsync(VoucherSource source, int? sourceId = null);

        // Expenses
        Task<List<ExpenseListItem>> SearchExpensesAsync(ExpenseFilter filter);
        Task<Expense> GetExpenseAsync(int id);
        Task<Expense> GetExpenseForUpdateAsync(int id);
        Task<ExpenseType> GetExpenseTypeAsync(int id);
        Task<List<ExpenseType>> GetExpenseTypesAsync();
        Task<ExpenseType> GetExpenseTypeForUpdateAsync(int id);
        Task<bool> ExpenseTypeNameExistsAsync(string name, int exceptId);
        Task<bool> ExpenseTypeIsUsedAsync(int id);
        void AddExpenseType(ExpenseType type);
        void RemoveExpenseType(ExpenseType type);
        void AddExpense(Expense expense);
        void RemoveExpense(Expense expense);

        Task SaveChangesAsync();

        /// <summary>Runs work in a (retry-safe) transaction; commits when <paramref name="commit"/> says so, else rolls back.</summary>
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable);
    }
}
