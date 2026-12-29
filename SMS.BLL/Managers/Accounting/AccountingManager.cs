using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.Accounting
{
    public partial class AccountingManager : IAccountingManager
    {
        private readonly IAccountingRepository _repo;

        public AccountingManager(IAccountingRepository repo)
        {
            _repo = repo;
        }

        // =====================================================================================
        // Chart of accounts
        // =====================================================================================

        public Task<List<AccountHead>> GetAccountsAsync() => _repo.GetAccountsAsync();

        public async Task<AccountHead> GetAccountAsync(int id) => (await _repo.GetAccountsAsync()).FirstOrDefault(a => a.Id == id);

        public async Task<Dictionary<int, decimal>> GetBalancesAsync(DateTime upTo)
        {
            var accounts = await _repo.GetAccountsAsync();
            var totals = (await _repo.GetTotalsAsync(null, upTo)).ToDictionary(t => t.AccountHeadId);
            return accounts.ToDictionary(
                a => a.Id,
                a => AccountingRules.SignedOpening(a) + (totals.TryGetValue(a.Id, out var t) ? t.Debit - t.Credit : 0));
        }

        public async Task<string> SuggestAccountCodeAsync(AccountType type) =>
            AccountingRules.NextAccountCode(type, await _repo.GetMaxCodeAsync(type));

        public async Task<AccountingResult> SaveAccountAsync(AccountHead input, string user)
        {
            if (input != null)
            {
                input.Code = input.Code?.Trim();
                input.Name = input.Name?.Trim();
                input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
                input.OpeningBalance = Math.Round(input.OpeningBalance, 2, MidpointRounding.AwayFromZero);
            }
            var error = AccountingRules.ValidateAccount(input);
            if (error != null) return AccountingResult.Fail(error);
            if (await _repo.CodeExistsAsync(input.Code, input.Id)) return AccountingResult.Fail("Another account already uses this code.");

            var now = DateTime.Now;
            if (input.Id == 0)
            {
                var account = new AccountHead
                {
                    Code = input.Code,
                    Name = input.Name,
                    AccountType = input.AccountType,
                    IsCashOrBank = input.IsCashOrBank,
                    IsActive = true,
                    Description = input.Description,
                    OpeningBalance = input.OpeningBalance,
                    CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
                };
                _repo.AddAccount(account);
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(account.Id);
            }

            var existing = await _repo.GetAccountForUpdateAsync(input.Id);
            if (existing == null) return AccountingResult.Fail("The account was not found.");
            var used = await _repo.AccountIsUsedAsync(existing.Id);
            if (used && existing.AccountType != input.AccountType)
                return AccountingResult.Fail("This account already has entries, so its type cannot be changed.");
            if (!input.IsActive || (existing.IsCashOrBank && !input.IsCashOrBank))
            {
                var settings = await _repo.GetSettingsAsync();
                if (settings != null && (settings.FeeCashAccountId == existing.Id || settings.FeeIncomeAccountId == existing.Id))
                    return AccountingResult.Fail("Fee collections are posted to this account. Choose another account in the accounts settings first.");
            }

            existing.Code = input.Code;
            existing.Name = input.Name;
            existing.AccountType = input.AccountType;
            existing.IsCashOrBank = input.IsCashOrBank;
            existing.IsActive = input.IsActive;
            existing.Description = input.Description;
            existing.OpeningBalance = input.OpeningBalance;
            existing.EditedBy = user;
            existing.EditedAt = now;
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(existing.Id);
        }

        public async Task<AccountingResult> DeleteAccountAsync(int id)
        {
            var account = await _repo.GetAccountForUpdateAsync(id);
            if (account == null) return AccountingResult.Fail("The account was not found.");
            if (!string.IsNullOrEmpty(account.SystemKey)) return AccountingResult.Fail("This is a built-in account and cannot be deleted. You can rename it.");
            if (await _repo.AccountIsUsedAsync(id)) return AccountingResult.Fail("This account is in use, so it cannot be deleted. Mark it inactive instead.");
            if (account.OpeningBalance != 0) return AccountingResult.Fail("This account has an opening balance. Set it to zero before deleting the account.");
            await _repo.RemoveAsync(account);
            return AccountingResult.Success(id);
        }

        // =====================================================================================
        // Settings
        // =====================================================================================

        public Task<AccountingSetting> GetSettingsAsync() => _repo.GetSettingsAsync();

        public async Task<AccountingResult> SaveSettingsAsync(DateTime? startDate, int? feeCashAccountId, int? feeIncomeAccountId, string user)
        {
            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (startDate.HasValue)
            {
                if (feeCashAccountId == null || !accounts.TryGetValue(feeCashAccountId.Value, out var cash) || !cash.IsCashOrBank || !cash.IsActive)
                    return AccountingResult.Fail("Choose the active cash or bank account fees are received into.");
                if (feeIncomeAccountId == null || !accounts.TryGetValue(feeIncomeAccountId.Value, out var income) || income.AccountType != AccountType.Income || !income.IsActive)
                    return AccountingResult.Fail("Choose the active income account for fee collections.");
            }

            var now = DateTime.Now;
            var settings = await _repo.GetSettingsForUpdateAsync();
            if (settings == null)
            {
                settings = new AccountingSetting { CreatedBy = user, CreatedAt = now };
                _repo.AddSettings(settings);
            }
            settings.StartDate = startDate?.Date;
            settings.FeeCashAccountId = feeCashAccountId;
            settings.FeeIncomeAccountId = feeIncomeAccountId;
            settings.EditedBy = user;
            settings.EditedAt = now;
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(settings.Id);
        }

        // =====================================================================================
        // Vouchers
        // =====================================================================================

        public Task<List<VoucherListItem>> SearchVouchersAsync(VoucherFilter filter) => _repo.SearchVouchersAsync(filter ?? new VoucherFilter());

        public Task<Voucher> GetVoucherAsync(int id) => _repo.GetVoucherAsync(id);

        public async Task<AccountingResult> CreateVoucherAsync(VoucherInput input, string user)
        {
            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            var (lines, error) = AccountingRules.Validate(input, accounts);
            if (error != null) return AccountingResult.Fail(error);

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var numbers = new Dictionary<string, string>();
                var voucher = await NewVoucherAsync(input.VoucherType, input.VoucherDate, input.Narration, input.Reference,
                    lines, VoucherSource.Manual, null, user, numbers);
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(voucher.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> UpdateVoucherAsync(int id, VoucherInput input, string user)
        {
            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            var (lines, error) = AccountingRules.Validate(input, accounts);
            if (error != null) return AccountingResult.Fail(error);

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var voucher = await _repo.GetVoucherForUpdateAsync(id);
                if (voucher == null) return AccountingResult.Fail("The voucher was not found.");
                if (voucher.IsCancelled) return AccountingResult.Fail("A cancelled voucher cannot be changed.");
                if (voucher.Source != VoucherSource.Manual)
                    return AccountingResult.Fail("This voucher was posted automatically. Change the fee payment or expense it came from instead.");
                if (voucher.VoucherType != input.VoucherType)
                    return AccountingResult.Fail("The voucher type cannot be changed. Cancel this voucher and make a new one.");

                voucher.VoucherDate = input.VoucherDate.Date;
                voucher.Narration = AccountingRules.Trim(input.Narration?.Trim(), 500);
                voucher.Reference = AccountingRules.Trim(input.Reference?.Trim(), 100);
                ReplaceLines(voucher, lines);
                voucher.EditedBy = user;
                voucher.EditedAt = DateTime.Now;
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(voucher.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> CancelVoucherAsync(int id, string reason, string user)
        {
            if (string.IsNullOrWhiteSpace(reason)) return AccountingResult.Fail("Write why the voucher is being cancelled.");
            var voucher = await _repo.GetVoucherForUpdateAsync(id);
            if (voucher == null) return AccountingResult.Fail("The voucher was not found.");
            if (voucher.IsCancelled) return AccountingResult.Fail("The voucher is already cancelled.");
            if (voucher.Source != VoucherSource.Manual)
                return AccountingResult.Fail("This voucher was posted automatically. Delete or change the fee payment or expense it came from instead.");

            Cancel(voucher, reason.Trim(), user);
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(id);
        }

        // =====================================================================================
        // Fee collections
        // =====================================================================================

        public async Task<FeeSyncResult> SyncFeeCollectionsAsync(string user, int? paymentId = null)
        {
            var settings = await _repo.GetSettingsAsync();
            if (settings?.StartDate == null || settings.FeeCashAccountId == null || settings.FeeIncomeAccountId == null)
                return new FeeSyncResult { Enabled = false };

            var cashId = settings.FeeCashAccountId.Value;
            var incomeId = settings.FeeIncomeAccountId.Value;
            var start = settings.StartDate.Value.Date;

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var result = new FeeSyncResult { Enabled = true };
                var payments = (await _repo.GetFeePaymentsAsync(start, paymentId)).ToDictionary(p => p.PaymentId);
                var vouchers = await _repo.GetSourceVouchersForUpdateAsync(VoucherSource.FeeCollection, paymentId);
                var bySource = vouchers.Where(v => v.SourceId.HasValue).ToDictionary(v => v.SourceId.Value);
                var numbers = new Dictionary<string, string>();
                var now = DateTime.Now;

                foreach (var p in payments.Values.OrderBy(p => p.PaidDate).ThenBy(p => p.PaymentId))
                {
                    var narration = AccountingRules.FeeNarration(p);
                    if (!bySource.TryGetValue(p.PaymentId, out var voucher))
                    {
                        if (p.Amount <= 0) continue;
                        await NewVoucherAsync(VoucherType.Receipt, p.PaidDate, narration, p.ReceiptNo, new List<VoucherLineInput>
                        {
                            new() { AccountHeadId = cashId, Debit = p.Amount },
                            new() { AccountHeadId = incomeId, Credit = p.Amount }
                        }, VoucherSource.FeeCollection, p.PaymentId, user, numbers);
                        result.Posted++;
                        continue;
                    }

                    if (p.Amount <= 0)
                    {
                        if (!voucher.IsCancelled)
                        {
                            Cancel(voucher, "The fee payment amount became zero.", user);
                            result.Cancelled++;
                        }
                        continue;
                    }

                    var changed = voucher.IsCancelled || voucher.Amount != p.Amount
                                  || voucher.VoucherDate.Date != p.PaidDate.Date || voucher.Narration != narration;
                    if (!changed) continue;

                    // Keep the accounts the voucher was first posted to; only the amount/date/text follow the payment.
                    var debitAccount = voucher.Lines.FirstOrDefault(l => l.Debit > 0)?.AccountHeadId ?? cashId;
                    var creditAccount = voucher.Lines.FirstOrDefault(l => l.Credit > 0)?.AccountHeadId ?? incomeId;
                    ReplaceLines(voucher, new List<VoucherLineInput>
                    {
                        new() { AccountHeadId = debitAccount, Debit = p.Amount },
                        new() { AccountHeadId = creditAccount, Credit = p.Amount }
                    });
                    voucher.VoucherDate = p.PaidDate.Date;
                    voucher.Narration = narration;
                    voucher.Reference = AccountingRules.Trim(p.ReceiptNo, 100);
                    voucher.IsCancelled = false;
                    voucher.CancelledAt = null;
                    voucher.CancelledBy = null;
                    voucher.CancelReason = null;
                    voucher.EditedBy = user;
                    voucher.EditedAt = now;
                    result.Updated++;
                }

                // Payments that were deleted (or moved before the start date).
                foreach (var voucher in vouchers.Where(v => !v.IsCancelled && v.SourceId.HasValue && !payments.ContainsKey(v.SourceId.Value)))
                {
                    Cancel(voucher, "The fee payment was deleted.", user);
                    result.Cancelled++;
                }

                if (result.Total > 0) await _repo.SaveChangesAsync();
                return result;
            }, _ => true);
        }

        // =====================================================================================
        // Reports
        // =====================================================================================

        public async Task<LedgerReport> GetLedgerAsync(int accountId, DateTime from, DateTime to)
        {
            var account = await GetAccountAsync(accountId);
            if (account == null) return null;
            from = from.Date;
            to = to.Date;
            if (to < from) (from, to) = (to, from);

            var before = (await _repo.GetTotalsAsync(from, null, accountId)).FirstOrDefault();
            var opening = AccountingRules.SignedOpening(account) + (before == null ? 0 : before.Debit - before.Credit);
            var report = new LedgerReport { Account = account, From = from, To = to, Opening = opening };

            var running = opening;
            foreach (var m in await _repo.GetMovementsAsync(accountId, from, to))
            {
                running += m.Debit - m.Credit;
                report.Rows.Add(new LedgerRow { Movement = m, Balance = running });
                report.TotalDebit += m.Debit;
                report.TotalCredit += m.Credit;
            }
            report.Closing = running;
            return report;
        }

        public async Task<TrialBalanceReport> GetTrialBalanceAsync(DateTime asOf, bool includeZero = false)
        {
            var accounts = await _repo.GetAccountsAsync();
            var balances = await GetBalancesAsync(asOf.Date);
            var report = new TrialBalanceReport { AsOf = asOf.Date };
            foreach (var account in accounts.OrderBy(a => a.AccountType).ThenBy(a => a.Code))
            {
                var balance = balances.TryGetValue(account.Id, out var b) ? b : 0;
                if (balance == 0 && !includeZero) continue;
                var row = new TrialBalanceRow
                {
                    Account = account,
                    Debit = balance > 0 ? balance : 0,
                    Credit = balance < 0 ? -balance : 0
                };
                report.Rows.Add(row);
                report.TotalDebit += row.Debit;
                report.TotalCredit += row.Credit;
            }
            return report;
        }

        // =====================================================================================
        // Expense types
        // =====================================================================================

        public Task<List<ExpenseType>> GetExpenseTypesAsync() => _repo.GetExpenseTypesAsync();

        public Task<ExpenseType> GetExpenseTypeAsync(int id) => _repo.GetExpenseTypeAsync(id);

        public async Task<AccountingResult> SaveExpenseTypeAsync(ExpenseType input, string user)
        {
            var name = input?.ExpenseTypeName?.Trim();
            if (string.IsNullOrEmpty(name)) return AccountingResult.Fail("Enter the expense type name.");
            if (name.Length > 100) return AccountingResult.Fail("The expense type name can be at most 100 characters.");
            if (await _repo.ExpenseTypeNameExistsAsync(name, input.Id)) return AccountingResult.Fail("An expense type with this name already exists.");

            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (input.AccountHeadId > 0 && (!accounts.TryGetValue(input.AccountHeadId, out var chosen) || chosen.AccountType != AccountType.Expense))
                return AccountingResult.Fail("Choose an expense account.");

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                var accountId = input.AccountHeadId;
                if (accountId <= 0)
                {
                    // No account chosen: give the type its own expense account, so the user never has to visit the chart.
                    var existing = accounts.Values.FirstOrDefault(a => a.AccountType == AccountType.Expense
                        && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        accountId = existing.Id;
                    }
                    else
                    {
                        var account = new AccountHead
                        {
                            Code = AccountingRules.NextAccountCode(AccountType.Expense, await _repo.GetMaxCodeAsync(AccountType.Expense)),
                            Name = AccountingRules.Trim(name, 120),
                            AccountType = AccountType.Expense,
                            IsActive = true,
                            CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
                        };
                        _repo.AddAccount(account);
                        await _repo.SaveChangesAsync();
                        accountId = account.Id;
                    }
                }

                var description = string.IsNullOrWhiteSpace(input.Description) ? null : AccountingRules.Trim(input.Description.Trim(), 300);
                if (input.Id == 0)
                {
                    var type = new ExpenseType
                    {
                        ExpenseTypeName = name,
                        Description = description,
                        AccountHeadId = accountId,
                        IsActive = true,
                        CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
                    };
                    _repo.AddExpenseType(type);
                    await _repo.SaveChangesAsync();
                    return AccountingResult.Success(type.Id);
                }

                var current = await _repo.GetExpenseTypeForUpdateAsync(input.Id);
                if (current == null) return AccountingResult.Fail("The expense type was not found.");
                current.ExpenseTypeName = name;
                current.Description = description;
                current.AccountHeadId = accountId;
                current.IsActive = input.IsActive;
                current.EditedBy = user;
                current.EditedAt = now;
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(current.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> DeleteExpenseTypeAsync(int id)
        {
            var type = await _repo.GetExpenseTypeForUpdateAsync(id);
            if (type == null) return AccountingResult.Fail("The expense type was not found.");
            if (await _repo.ExpenseTypeIsUsedAsync(id))
                return AccountingResult.Fail("Expenses are recorded under this type, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveExpenseType(type);
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(id);
        }

        // =====================================================================================
        // Expenses
        // =====================================================================================

        public Task<List<ExpenseListItem>> SearchExpensesAsync(ExpenseFilter filter) => _repo.SearchExpensesAsync(filter ?? new ExpenseFilter());

        public Task<Expense> GetExpenseAsync(int id) => _repo.GetExpenseAsync(id);

        public async Task<AccountingResult> SaveExpenseAsync(Expense input, string user)
        {
            if (input == null) return AccountingResult.Fail("The expense is empty.");
            if (input.ExpenseDate == default) return AccountingResult.Fail("Enter the expense date.");
            var amount = Math.Round(input.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0) return AccountingResult.Fail("Enter an amount greater than zero.");
            if (amount > AccountingRules.MaxAmount) return AccountingResult.Fail("The amount is too large.");

            var type = await _repo.GetExpenseTypeAsync(input.ExpenseTypeId);
            if (type == null) return AccountingResult.Fail("Choose the expense type.");
            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (!accounts.TryGetValue(input.PaidFromAccountId, out var paidFrom) || !paidFrom.IsCashOrBank || !paidFrom.IsActive)
                return AccountingResult.Fail("Choose the cash or bank account the money was paid from.");
            if (!accounts.TryGetValue(type.AccountHeadId, out var expenseAccount) || !expenseAccount.IsActive)
                return AccountingResult.Fail("The expense account of this type is inactive. Choose another account for the type first.");

            var paidTo = string.IsNullOrWhiteSpace(input.PaidTo) ? null : AccountingRules.Trim(input.PaidTo.Trim(), 150);
            var description = string.IsNullOrWhiteSpace(input.Description) ? null : AccountingRules.Trim(input.Description.Trim(), 500);
            var reference = string.IsNullOrWhiteSpace(input.ReferenceNo) ? null : AccountingRules.Trim(input.ReferenceNo.Trim(), 100);
            var narration = ExpenseNarration(type.ExpenseTypeName, description, paidTo);
            var lines = new List<VoucherLineInput>
            {
                new() { AccountHeadId = type.AccountHeadId, Debit = amount, Note = type.ExpenseTypeName },
                new() { AccountHeadId = paidFrom.Id, Credit = amount }
            };

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                Expense expense;
                if (input.Id == 0)
                {
                    if (!type.IsActive) return AccountingResult.Fail("This expense type is inactive.");
                    expense = new Expense { CreatedBy = user, CreatedAt = now };
                    _repo.AddExpense(expense);
                }
                else
                {
                    expense = await _repo.GetExpenseForUpdateAsync(input.Id);
                    if (expense == null) return AccountingResult.Fail("The expense was not found.");
                    if (!type.IsActive && expense.ExpenseTypeId != type.Id) return AccountingResult.Fail("This expense type is inactive.");
                }

                expense.ExpenseDate = input.ExpenseDate.Date;
                expense.ExpenseTypeId = type.Id;
                expense.Amount = amount;
                expense.PaidFromAccountId = paidFrom.Id;
                expense.PaidTo = paidTo;
                expense.Description = description;
                expense.ReferenceNo = reference;
                expense.EditedBy = user;
                expense.EditedAt = now;
                await _repo.SaveChangesAsync(); // gives a new expense its Id

                var voucher = expense.VoucherId.HasValue ? await _repo.GetVoucherForUpdateAsync(expense.VoucherId.Value) : null;
                if (voucher == null)
                {
                    voucher = await NewVoucherAsync(VoucherType.Payment, expense.ExpenseDate, narration, reference, lines,
                        VoucherSource.Expense, expense.Id, user, new Dictionary<string, string>());
                    await _repo.SaveChangesAsync();
                    expense.VoucherId = voucher.Id;
                }
                else
                {
                    voucher.VoucherDate = expense.ExpenseDate;
                    voucher.Narration = narration;
                    voucher.Reference = reference;
                    voucher.IsCancelled = false;
                    ReplaceLines(voucher, lines);
                    voucher.EditedBy = user;
                    voucher.EditedAt = now;
                }
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(expense.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> DeleteExpenseAsync(int id, string user)
        {
            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var expense = await _repo.GetExpenseForUpdateAsync(id);
                if (expense == null) return AccountingResult.Fail("The expense was not found.");
                if (expense.VoucherId.HasValue)
                {
                    var voucher = await _repo.GetVoucherForUpdateAsync(expense.VoucherId.Value);
                    if (voucher != null && !voucher.IsCancelled) Cancel(voucher, "The expense was deleted.", user);
                }
                _repo.RemoveExpense(expense);
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(id);
            }, r => r.Ok);
        }

        // =====================================================================================
        // Vouchers owned by another module's record
        // =====================================================================================

        public async Task<AccountingResult> PostSourcePaymentAsync(VoucherSource source, int sourceId, DateTime date, decimal amount,
            int debitAccountId, int paidFromAccountId, string narration, string reference, string user)
        {
            if (source == VoucherSource.Manual || sourceId <= 0) return AccountingResult.Fail("The voucher has no source record.");
            amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0) return await CancelSourceVoucherAsync(source, sourceId, "Nothing was paid.", user);

            var settings = await _repo.GetSettingsAsync();
            if (settings?.StartDate == null || date.Date < settings.StartDate.Value.Date) return AccountingResult.Success(0);

            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (!accounts.TryGetValue(paidFromAccountId, out var paidFrom) || !paidFrom.IsCashOrBank || !paidFrom.IsActive)
                return AccountingResult.Fail("Choose the active cash or bank account the money was paid from.");
            if (!accounts.TryGetValue(debitAccountId, out var debit) || !debit.IsActive)
                return AccountingResult.Fail("The purchases account is missing or inactive. Choose one in the settings.");

            var lines = new List<VoucherLineInput>
            {
                new() { AccountHeadId = debit.Id, Debit = amount },
                new() { AccountHeadId = paidFrom.Id, Credit = amount }
            };

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var voucher = (await _repo.GetSourceVouchersForUpdateAsync(source, sourceId)).FirstOrDefault();
                if (voucher == null)
                {
                    voucher = await NewVoucherAsync(VoucherType.Payment, date, narration, reference, lines, source, sourceId, user, new Dictionary<string, string>());
                }
                else
                {
                    voucher.VoucherDate = date.Date;
                    voucher.Narration = AccountingRules.Trim(narration?.Trim(), 500);
                    voucher.Reference = AccountingRules.Trim(reference?.Trim(), 100);
                    voucher.IsCancelled = false;
                    voucher.CancelledAt = null;
                    voucher.CancelledBy = null;
                    voucher.CancelReason = null;
                    ReplaceLines(voucher, lines);
                    voucher.EditedBy = user;
                    voucher.EditedAt = DateTime.Now;
                }
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(voucher.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> CancelSourceVoucherAsync(VoucherSource source, int sourceId, string reason, string user)
        {
            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var vouchers = await _repo.GetSourceVouchersForUpdateAsync(source, sourceId);
                foreach (var v in vouchers.Where(v => !v.IsCancelled)) Cancel(v, reason, user);
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(vouchers.FirstOrDefault()?.Id ?? 0);
            }, r => r.Ok);
        }

        // =====================================================================================
        // Helpers
        // =====================================================================================

        /// <summary>Adds a numbered voucher (not yet saved). <paramref name="numbers"/> remembers the last number per prefix within one transaction.</summary>
        private async Task<Voucher> NewVoucherAsync(VoucherType type, DateTime date, string narration, string reference,
            List<VoucherLineInput> lines, VoucherSource source, int? sourceId, string user, Dictionary<string, string> numbers)
        {
            var prefix = AccountingRules.NumberPrefix(type, date);
            if (!numbers.TryGetValue(prefix, out var last))
                last = await _repo.GetLastVoucherNoAsync(prefix);
            var number = AccountingRules.NextNumber(prefix, last);
            numbers[prefix] = number;

            var now = DateTime.Now;
            var voucher = new Voucher
            {
                VoucherNo = number,
                VoucherType = type,
                VoucherDate = date.Date,
                Narration = AccountingRules.Trim(narration?.Trim(), 500),
                Reference = AccountingRules.Trim(reference?.Trim(), 100),
                Source = source,
                SourceId = sourceId,
                CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
            };
            ReplaceLines(voucher, lines);
            _repo.AddVoucher(voucher);
            return voucher;
        }

        private void ReplaceLines(Voucher voucher, List<VoucherLineInput> lines)
        {
            if (voucher.Lines.Count > 0)
            {
                _repo.RemoveLines(voucher.Lines.ToList());
                voucher.Lines.Clear();
            }
            foreach (var l in lines)
            {
                voucher.Lines.Add(new VoucherLine
                {
                    AccountHeadId = l.AccountHeadId,
                    Debit = l.Debit,
                    Credit = l.Credit,
                    Note = AccountingRules.Trim(l.Note, 300)
                });
            }
            voucher.Amount = lines.Sum(l => l.Debit);
        }

        private static void Cancel(Voucher voucher, string reason, string user)
        {
            voucher.IsCancelled = true;
            voucher.CancelledAt = DateTime.Now;
            voucher.CancelledBy = user;
            voucher.CancelReason = AccountingRules.Trim(reason, 300);
        }

        private static string ExpenseNarration(string typeName, string description, string paidTo)
        {
            var text = string.IsNullOrEmpty(description) ? typeName : $"{typeName}: {description}";
            if (!string.IsNullOrEmpty(paidTo)) text += $" - paid to {paidTo}";
            return AccountingRules.Trim(text, 500);
        }
    }
}
