using SMS.Entities.Accounting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SMS.BLL.Managers.Accounting
{
    /// <summary>
    /// The bookkeeping rules with no database in them: what a valid voucher is, how vouchers are
    /// numbered, and which side an account's balance sits on. Error strings are English keys the
    /// screens translate.
    /// </summary>
    public static class AccountingRules
    {
        public const decimal MaxAmount = 999_999_999_999m;

        /// <summary>Assets and expenses grow on the debit side; liabilities, equity and income on the credit side.</summary>
        public static bool IsDebitNormal(AccountType type) => type == AccountType.Asset || type == AccountType.Expense;

        public static string Prefix(VoucherType type) => type switch
        {
            VoucherType.Receipt => "RV",
            VoucherType.Payment => "PV",
            VoucherType.Contra => "CV",
            _ => "JV"
        };

        /// <summary>"RV-2026-" — vouchers are numbered per type and per calendar year.</summary>
        public static string NumberPrefix(VoucherType type, DateTime date) =>
            $"{Prefix(type)}-{date.Year.ToString(CultureInfo.InvariantCulture)}-";

        /// <summary>The number after <paramref name="lastNo"/> (or the first of the year when there is none).</summary>
        public static string NextNumber(string prefix, string lastNo)
        {
            var next = 1;
            if (!string.IsNullOrEmpty(lastNo) && lastNo.StartsWith(prefix, StringComparison.Ordinal)
                && int.TryParse(lastNo.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var last))
            {
                next = last + 1;
            }
            return prefix + next.ToString("00000", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The account's opening balance as a signed number (debit positive), from the amount a
        /// person typed on the account's normal side.
        /// </summary>
        public static decimal SignedOpening(AccountHead account) =>
            IsDebitNormal(account.AccountType) ? account.OpeningBalance : -account.OpeningBalance;

        /// <summary>Drops empty rows, rounds to paisa, and checks the voucher. Returns the clean lines, or the reason it cannot be posted.</summary>
        public static (List<VoucherLineInput> Lines, string Error) Validate(VoucherInput input, IReadOnlyDictionary<int, AccountHead> accounts)
        {
            if (input == null) return (null, "The voucher is empty.");
            if (!Enum.IsDefined(typeof(VoucherType), input.VoucherType)) return (null, "Choose the voucher type.");
            if (input.VoucherDate == default) return (null, "Enter the voucher date.");

            var lines = new List<VoucherLineInput>();
            foreach (var raw in input.Lines ?? new List<VoucherLineInput>())
            {
                if (raw == null) continue;
                var debit = Math.Round(raw.Debit, 2, MidpointRounding.AwayFromZero);
                var credit = Math.Round(raw.Credit, 2, MidpointRounding.AwayFromZero);
                if (raw.AccountHeadId <= 0 && debit == 0 && credit == 0) continue; // blank row

                if (raw.AccountHeadId <= 0) return (null, "Choose an account on every line that has an amount.");
                if (debit < 0 || credit < 0) return (null, "Amounts cannot be negative.");
                if (debit > 0 && credit > 0) return (null, "A line can have a debit or a credit, not both.");
                if (debit == 0 && credit == 0) return (null, "Enter a debit or credit amount on every line.");
                if (debit > MaxAmount || credit > MaxAmount) return (null, "The amount is too large.");
                if (!accounts.TryGetValue(raw.AccountHeadId, out var account)) return (null, "An account on the voucher no longer exists.");
                if (!account.IsActive) return (null, "An account on the voucher is inactive.");

                lines.Add(new VoucherLineInput
                {
                    AccountHeadId = raw.AccountHeadId,
                    Debit = debit,
                    Credit = credit,
                    Note = string.IsNullOrWhiteSpace(raw.Note) ? null : raw.Note.Trim()
                });
            }

            if (lines.Count < 2) return (null, "A voucher needs at least two lines: one debit and one credit.");
            var totalDebit = lines.Sum(l => l.Debit);
            var totalCredit = lines.Sum(l => l.Credit);
            if (totalDebit == 0) return (null, "A voucher needs at least two lines: one debit and one credit.");
            if (totalDebit != totalCredit) return (null, "Total debit and total credit must be equal.");

            bool IsCash(VoucherLineInput l) => accounts[l.AccountHeadId].IsCashOrBank;
            switch (input.VoucherType)
            {
                case VoucherType.Receipt when !lines.Any(l => l.Debit > 0 && IsCash(l)):
                    return (null, "A receipt voucher must debit a cash or bank account (where the money came in).");
                case VoucherType.Payment when !lines.Any(l => l.Credit > 0 && IsCash(l)):
                    return (null, "A payment voucher must credit a cash or bank account (where the money went out from).");
                case VoucherType.Contra when !lines.All(IsCash):
                    return (null, "A contra voucher moves money between cash and bank accounts only.");
            }

            return (lines, null);
        }

        /// <summary>Checks an account before it is saved.</summary>
        public static string ValidateAccount(AccountHead account)
        {
            if (account == null) return "The account is empty.";
            if (string.IsNullOrWhiteSpace(account.Code)) return "Enter the account code.";
            if (account.Code.Trim().Length > 20) return "The account code can be at most 20 characters.";
            if (string.IsNullOrWhiteSpace(account.Name)) return "Enter the account name.";
            if (!Enum.IsDefined(typeof(AccountType), account.AccountType)) return "Choose the account type.";
            if (account.IsCashOrBank && account.AccountType != AccountType.Asset) return "Only an asset account can be a cash or bank account.";
            if (account.OpeningBalance < 0) return "Enter the opening balance as a positive amount on the account's usual side.";
            if (account.OpeningBalance > MaxAmount) return "The amount is too large.";
            return null;
        }

        /// <summary>The next free code in the type's series (1xxx assets … 5xxx expenses).</summary>
        public static string NextAccountCode(AccountType type, string maxCode)
        {
            var seriesStart = (int)type * 1000 + 1;
            if (!string.IsNullOrEmpty(maxCode) && int.TryParse(maxCode, NumberStyles.None, CultureInfo.InvariantCulture, out var max) && max >= seriesStart - 1)
                return (max + 1).ToString(CultureInfo.InvariantCulture);
            return seriesStart.ToString(CultureInfo.InvariantCulture);
        }

        public static string FeeNarration(FeePaymentPosting p)
        {
            var who = string.IsNullOrWhiteSpace(p.StudentName) ? p.UniqueId : $"{p.StudentName} ({p.UniqueId})";
            var receipt = string.IsNullOrWhiteSpace(p.ReceiptNo) ? "" : $" - Receipt {p.ReceiptNo}";
            return Trim($"Fee collection{receipt} - {who}", 500);
        }

        public static string Trim(string value, int max) =>
            string.IsNullOrEmpty(value) || value.Length <= max ? value : value[..max];
    }
}
