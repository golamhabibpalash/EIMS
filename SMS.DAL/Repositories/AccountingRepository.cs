using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public partial class AccountingRepository : Repository<AccountHead>, IAccountingRepository
    {
        public AccountingRepository(ApplicationDbContext context) : base(context)
        {
        }

        // ---- Chart of accounts ------------------------------------------------------------

        public Task<List<AccountHead>> GetAccountsAsync() =>
            _context.AccountHeads.OrderBy(a => a.AccountType).ThenBy(a => a.Code).ToListAsync();

        public Task<AccountHead> GetAccountForUpdateAsync(int id) =>
            _context.AccountHeads.AsTracking().FirstOrDefaultAsync(a => a.Id == id);

        public Task<bool> CodeExistsAsync(string code, int exceptId) =>
            _context.AccountHeads.AnyAsync(a => a.Code == code && a.Id != exceptId);

        public async Task<bool> AccountIsUsedAsync(int id) =>
            await _context.VoucherLines.AnyAsync(l => l.AccountHeadId == id)
            || await _context.ExpenseTypes.AnyAsync(t => t.AccountHeadId == id)
            || await _context.Expenses.AnyAsync(e => e.PaidFromAccountId == id)
            || await _context.DonationFunds.AnyAsync(f => f.AccountHeadId == id)
            || await _context.Donations.AnyAsync(d => d.ReceivedIntoAccountId == id)
            || await _context.AccountingSettings.AnyAsync(s => s.FeeCashAccountId == id || s.FeeIncomeAccountId == id);

        public async Task<string> GetMaxCodeAsync(AccountType type)
        {
            var codes = await _context.AccountHeads.Where(a => a.AccountType == type).Select(a => a.Code).ToListAsync();
            return codes.OrderBy(c => c.Length).ThenBy(c => c, StringComparer.Ordinal).LastOrDefault();
        }

        public void AddAccount(AccountHead account) => _context.AccountHeads.Add(account);

        // ---- Settings ------------------------------------------------------------------

        public Task<AccountingSetting> GetSettingsAsync() =>
            _context.AccountingSettings.OrderBy(s => s.Id).FirstOrDefaultAsync();

        public Task<AccountingSetting> GetSettingsForUpdateAsync() =>
            _context.AccountingSettings.AsTracking().OrderBy(s => s.Id).FirstOrDefaultAsync();

        public void AddSettings(AccountingSetting settings) => _context.AccountingSettings.Add(settings);

        // ---- Vouchers ------------------------------------------------------------------

        public Task<Voucher> GetVoucherAsync(int id) =>
            _context.Vouchers
                .Include(v => v.Lines).ThenInclude(l => l.AccountHead)
                .AsSplitQuery()
                .FirstOrDefaultAsync(v => v.Id == id);

        public Task<Voucher> GetVoucherForUpdateAsync(int id) =>
            _context.Vouchers.AsTracking()
                .Include(v => v.Lines)
                .FirstOrDefaultAsync(v => v.Id == id);

        public async Task<List<VoucherListItem>> SearchVouchersAsync(VoucherFilter filter)
        {
            var query = _context.Vouchers.AsQueryable();
            if (filter.From.HasValue) query = query.Where(v => v.VoucherDate >= filter.From.Value);
            if (filter.To.HasValue)
            {
                var end = filter.To.Value.Date.AddDays(1);
                query = query.Where(v => v.VoucherDate < end);
            }
            if (filter.Type.HasValue) query = query.Where(v => v.VoucherType == filter.Type.Value);
            if (filter.Source.HasValue) query = query.Where(v => v.Source == filter.Source.Value);
            if (!filter.IncludeCancelled) query = query.Where(v => !v.IsCancelled);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim().ToLower();
                query = query.Where(v => v.VoucherNo.ToLower().Contains(s)
                                         || (v.Narration != null && v.Narration.ToLower().Contains(s))
                                         || (v.Reference != null && v.Reference.ToLower().Contains(s)));
            }

            return await query
                .OrderByDescending(v => v.VoucherDate).ThenByDescending(v => v.Id)
                .Take(filter.Take)
                .Select(v => new VoucherListItem
                {
                    Id = v.Id,
                    VoucherNo = v.VoucherNo,
                    VoucherType = v.VoucherType,
                    VoucherDate = v.VoucherDate,
                    Narration = v.Narration,
                    Reference = v.Reference,
                    Source = v.Source,
                    Amount = v.Amount,
                    IsCancelled = v.IsCancelled
                })
                .ToListAsync();
        }

        public async Task<string> GetLastVoucherNoAsync(string prefix)
        {
            // Zero-padded numbers sort as text until a year passes 99999 vouchers; longer wins then.
            return await _context.Vouchers
                .Where(v => v.VoucherNo.StartsWith(prefix))
                .OrderByDescending(v => v.VoucherNo.Length).ThenByDescending(v => v.VoucherNo)
                .Select(v => v.VoucherNo)
                .FirstOrDefaultAsync();
        }

        public void AddVoucher(Voucher voucher) => _context.Vouchers.Add(voucher);

        public void RemoveLines(IEnumerable<VoucherLine> lines) => _context.VoucherLines.RemoveRange(lines);

        // ---- Ledger / trial balance ----------------------------------------------------

        public async Task<List<AccountTotals>> GetTotalsAsync(DateTime? before, DateTime? upToInclusive, int? accountId = null)
        {
            var query = _context.VoucherLines.Where(l => !l.Voucher.IsCancelled);
            if (before.HasValue) query = query.Where(l => l.Voucher.VoucherDate < before.Value);
            if (upToInclusive.HasValue)
            {
                var end = upToInclusive.Value.Date.AddDays(1);
                query = query.Where(l => l.Voucher.VoucherDate < end);
            }
            if (accountId.HasValue) query = query.Where(l => l.AccountHeadId == accountId.Value);

            return await query
                .GroupBy(l => l.AccountHeadId)
                .Select(g => new AccountTotals
                {
                    AccountHeadId = g.Key,
                    Debit = g.Sum(l => l.Debit),
                    Credit = g.Sum(l => l.Credit)
                })
                .ToListAsync();
        }

        public async Task<List<LedgerMovement>> GetMovementsAsync(int accountId, DateTime from, DateTime toInclusive)
        {
            var start = from.Date;
            var end = toInclusive.Date.AddDays(1);
            return await _context.VoucherLines
                .Where(l => l.AccountHeadId == accountId && !l.Voucher.IsCancelled
                            && l.Voucher.VoucherDate >= start && l.Voucher.VoucherDate < end)
                .OrderBy(l => l.Voucher.VoucherDate).ThenBy(l => l.VoucherId).ThenBy(l => l.Id)
                .Select(l => new LedgerMovement
                {
                    VoucherId = l.VoucherId,
                    VoucherNo = l.Voucher.VoucherNo,
                    VoucherType = l.Voucher.VoucherType,
                    VoucherDate = l.Voucher.VoucherDate,
                    Narration = l.Voucher.Narration,
                    Note = l.Note,
                    Debit = l.Debit,
                    Credit = l.Credit
                })
                .ToListAsync();
        }

        // ---- Fee collections -----------------------------------------------------------

        public async Task<List<FeePaymentPosting>> GetFeePaymentsAsync(DateTime since, int? paymentId = null)
        {
            var start = since.Date;
            var query = _context.StudentPayment.Where(p => p.PaidDate >= start);
            if (paymentId.HasValue) query = query.Where(p => p.Id == paymentId.Value);

            var rows = await query
                .Select(p => new
                {
                    p.Id,
                    p.PaidDate,
                    p.TotalPayment,
                    p.ReceiptNo,
                    StudentName = p.Student != null ? p.Student.Name : null,
                    p.UniqueId
                })
                .ToListAsync();

            return rows.Select(p => new FeePaymentPosting
            {
                PaymentId = p.Id,
                PaidDate = p.PaidDate,
                // TotalPayment is a double; the books keep exact money.
                Amount = Math.Round((decimal)p.TotalPayment, 2, MidpointRounding.AwayFromZero),
                ReceiptNo = p.ReceiptNo,
                StudentName = p.StudentName,
                UniqueId = p.UniqueId
            }).ToList();
        }

        public Task<List<Voucher>> GetSourceVouchersForUpdateAsync(VoucherSource source, int? sourceId = null)
        {
            var query = _context.Vouchers.AsTracking().Include(v => v.Lines).Where(v => v.Source == source);
            if (sourceId.HasValue) query = query.Where(v => v.SourceId == sourceId.Value);
            return query.ToListAsync();
        }

        // ---- Expenses ------------------------------------------------------------------

        public async Task<List<ExpenseListItem>> SearchExpensesAsync(ExpenseFilter filter)
        {
            var query = _context.Expenses.AsQueryable();
            if (filter.From.HasValue) query = query.Where(e => e.ExpenseDate >= filter.From.Value.Date);
            if (filter.To.HasValue)
            {
                var end = filter.To.Value.Date.AddDays(1);
                query = query.Where(e => e.ExpenseDate < end);
            }
            if (filter.ExpenseTypeId.HasValue) query = query.Where(e => e.ExpenseTypeId == filter.ExpenseTypeId.Value);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim().ToLower();
                query = query.Where(e => (e.PaidTo != null && e.PaidTo.ToLower().Contains(s))
                                         || (e.Description != null && e.Description.ToLower().Contains(s))
                                         || (e.ReferenceNo != null && e.ReferenceNo.ToLower().Contains(s)));
            }

            return await query
                .OrderByDescending(e => e.ExpenseDate).ThenByDescending(e => e.Id)
                .Select(e => new ExpenseListItem
                {
                    Id = e.Id,
                    ExpenseDate = e.ExpenseDate,
                    ExpenseTypeName = e.ExpenseType.ExpenseTypeName,
                    Amount = e.Amount,
                    PaidFromName = e.PaidFromAccount.Name,
                    PaidTo = e.PaidTo,
                    Description = e.Description,
                    ReferenceNo = e.ReferenceNo,
                    VoucherId = e.VoucherId,
                    VoucherNo = e.Voucher != null ? e.Voucher.VoucherNo : null
                })
                .ToListAsync();
        }

        public Task<Expense> GetExpenseAsync(int id) =>
            _context.Expenses.Include(e => e.ExpenseType).Include(e => e.PaidFromAccount).Include(e => e.Voucher)
                .FirstOrDefaultAsync(e => e.Id == id);

        public Task<Expense> GetExpenseForUpdateAsync(int id) =>
            _context.Expenses.AsTracking().FirstOrDefaultAsync(e => e.Id == id);

        public Task<ExpenseType> GetExpenseTypeAsync(int id) =>
            _context.ExpenseTypes.Include(t => t.AccountHead).FirstOrDefaultAsync(t => t.Id == id);

        public Task<List<ExpenseType>> GetExpenseTypesAsync() =>
            _context.ExpenseTypes.Include(t => t.AccountHead).OrderBy(t => t.ExpenseTypeName).ToListAsync();

        public Task<ExpenseType> GetExpenseTypeForUpdateAsync(int id) =>
            _context.ExpenseTypes.AsTracking().FirstOrDefaultAsync(t => t.Id == id);

        public Task<bool> ExpenseTypeNameExistsAsync(string name, int exceptId)
        {
            var n = name.Trim().ToLower();
            return _context.ExpenseTypes.AnyAsync(t => t.ExpenseTypeName.ToLower() == n && t.Id != exceptId);
        }

        public Task<bool> ExpenseTypeIsUsedAsync(int id) => _context.Expenses.AnyAsync(e => e.ExpenseTypeId == id);

        public void AddExpenseType(ExpenseType type) => _context.ExpenseTypes.Add(type);

        public void RemoveExpenseType(ExpenseType type) => _context.ExpenseTypes.Remove(type);

        public void AddExpense(Expense expense) => _context.Expenses.Add(expense);

        public void RemoveExpense(Expense expense) => _context.Expenses.Remove(expense);

        public Task SaveChangesAsync() => _context.SaveChangesAsync();

        public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> work, Func<T, bool> commit, IsolationLevel isolationLevel = IsolationLevel.Serializable)
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(isolationLevel);
                T result;
                try
                {
                    result = await work();
                }
                catch
                {
                    // Leave nothing half-added behind: callers (e.g. fee payments) keep using this
                    // request's context, and a later SaveChanges must not retry a failed posting.
                    _context.ChangeTracker.Clear();
                    throw;
                }
                if (commit(result))
                {
                    await transaction.CommitAsync();
                }
                else
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                }
                return result;
            });
        }
    }
}
