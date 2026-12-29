using SMS.BLL.Contracts;
using SMS.Entities.Accounting;
using SMS.Entities.Donations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.Accounting
{
    /// <summary>Finance › Donations. Lives with the accounts so a donation and its voucher share one transaction.</summary>
    public partial class AccountingManager : IDonationManager
    {
        // =====================================================================================
        // Donors
        // =====================================================================================

        public Task<List<DonorListItem>> SearchDonorsAsync(DonorFilter filter) => _repo.SearchDonorsAsync(filter ?? new DonorFilter());

        public Task<List<Donor>> GetDonorsAsync() => _repo.GetDonorsAsync();

        public Task<Donor> GetDonorAsync(int id) => _repo.GetDonorAsync(id);

        public async Task<AccountingResult> SaveDonorAsync(Donor input, DateTime today, string user)
        {
            DonationRules.Normalise(input);
            var error = DonationRules.ValidateDonor(input, today);
            if (error != null) return AccountingResult.Fail(error);
            if (await _repo.DonorExistsAsync(input.Name, input.Phone, input.Id))
                return AccountingResult.Fail("A donor with this name and phone already exists.");

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                if (input.Id == 0)
                {
                    var donor = await NewDonorAsync(input, user);
                    await _repo.SaveChangesAsync();
                    return AccountingResult.Success(donor.Id);
                }

                var current = await _repo.GetDonorForUpdateAsync(input.Id);
                if (current == null) return AccountingResult.Fail("The donor was not found.");
                CopyDonor(input, current);
                current.IsActive = input.IsActive;
                current.EditedBy = user;
                current.EditedAt = now;
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(current.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> DeleteDonorAsync(int id)
        {
            var donor = await _repo.GetDonorForUpdateAsync(id);
            if (donor == null) return AccountingResult.Fail("The donor was not found.");
            if (await _repo.DonorIsUsedAsync(id))
                return AccountingResult.Fail("Donations are recorded for this donor, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveDonor(donor);
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(id);
        }

        // =====================================================================================
        // Funds
        // =====================================================================================

        public Task<List<DonationFund>> GetFundsAsync() => _repo.GetDonationFundsAsync();

        public async Task<AccountingResult> SaveFundAsync(DonationFund input, string user)
        {
            var name = input?.Name?.Trim();
            if (string.IsNullOrEmpty(name)) return AccountingResult.Fail("Enter the fund name.");
            if (name.Length > 100) return AccountingResult.Fail("The fund name can be at most 100 characters.");
            if (await _repo.DonationFundNameExistsAsync(name, input.Id)) return AccountingResult.Fail("A fund with this name already exists.");

            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (input.AccountHeadId > 0 && (!accounts.TryGetValue(input.AccountHeadId, out var chosen) || chosen.AccountType != AccountType.Income))
                return AccountingResult.Fail("Choose an income account.");

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;
                var accountId = input.AccountHeadId;
                if (accountId <= 0)
                {
                    // No account chosen: give the fund its own income account, so nobody has to visit the chart.
                    var existing = accounts.Values.FirstOrDefault(a => a.AccountType == AccountType.Income
                        && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        accountId = existing.Id;
                    }
                    else
                    {
                        var account = new AccountHead
                        {
                            Code = AccountingRules.NextAccountCode(AccountType.Income, await _repo.GetMaxCodeAsync(AccountType.Income)),
                            Name = AccountingRules.Trim(name, 120),
                            AccountType = AccountType.Income,
                            IsActive = true,
                            Description = "Donations",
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
                    var fund = new DonationFund
                    {
                        Name = name,
                        Description = description,
                        AccountHeadId = accountId,
                        IsActive = true,
                        CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
                    };
                    _repo.AddDonationFund(fund);
                    await _repo.SaveChangesAsync();
                    return AccountingResult.Success(fund.Id);
                }

                var current = await _repo.GetDonationFundForUpdateAsync(input.Id);
                if (current == null) return AccountingResult.Fail("The fund was not found.");
                current.Name = name;
                current.Description = description;
                current.AccountHeadId = accountId;
                current.IsActive = input.IsActive;
                current.EditedBy = user;
                current.EditedAt = now;
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(current.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> DeleteFundAsync(int id)
        {
            var fund = await _repo.GetDonationFundForUpdateAsync(id);
            if (fund == null) return AccountingResult.Fail("The fund was not found.");
            if (await _repo.DonationFundIsUsedAsync(id))
                return AccountingResult.Fail("Donations are recorded under this fund, so it cannot be deleted. Mark it inactive instead.");
            _repo.RemoveDonationFund(fund);
            await _repo.SaveChangesAsync();
            return AccountingResult.Success(id);
        }

        // =====================================================================================
        // Donations
        // =====================================================================================

        public Task<List<DonationListItem>> SearchDonationsAsync(DonationFilter filter) => _repo.SearchDonationsAsync(filter ?? new DonationFilter());

        public Task<Donation> GetDonationAsync(int id) => _repo.GetDonationAsync(id);

        public async Task<AccountingResult> SaveDonationAsync(Donation input, Donor newDonor, DateTime today, string user)
        {
            if (input == null) return AccountingResult.Fail("The donation is empty.");
            if (input.DonationDate == default) return AccountingResult.Fail("Enter the donation date.");
            if (input.DonationDate.Date > today.Date) return AccountingResult.Fail("The donation date cannot be in the future.");
            var amount = Math.Round(input.Amount, 2, MidpointRounding.AwayFromZero);
            if (amount <= 0) return AccountingResult.Fail("Enter an amount greater than zero.");
            if (amount > AccountingRules.MaxAmount) return AccountingResult.Fail("The amount is too large.");
            if (!Enum.IsDefined(typeof(DonationMethod), input.Method)) return AccountingResult.Fail("Choose how the donation was received.");

            if (newDonor != null)
            {
                DonationRules.Normalise(newDonor);
                var donorError = DonationRules.ValidateDonor(newDonor, today);
                if (donorError != null) return AccountingResult.Fail(donorError);
                if (await _repo.DonorExistsAsync(newDonor.Name, newDonor.Phone, 0))
                    return AccountingResult.Fail("A donor with this name and phone already exists. Choose the donor from the list.");
            }

            var fund = await _repo.GetDonationFundAsync(input.DonationFundId);
            if (fund == null) return AccountingResult.Fail("Choose the fund / purpose of the donation.");
            var accounts = (await _repo.GetAccountsAsync()).ToDictionary(a => a.Id);
            if (!accounts.TryGetValue(input.ReceivedIntoAccountId, out var receivedInto) || !receivedInto.IsCashOrBank || !receivedInto.IsActive)
                return AccountingResult.Fail("Choose the cash or bank account the money was received into.");
            if (!accounts.TryGetValue(fund.AccountHeadId, out var incomeAccount) || !incomeAccount.IsActive)
                return AccountingResult.Fail("The income account of this fund is inactive. Choose another account for the fund first.");

            var reference = string.IsNullOrWhiteSpace(input.ReferenceNo) ? null : AccountingRules.Trim(input.ReferenceNo.Trim(), 100);
            var note = string.IsNullOrWhiteSpace(input.Note) ? null : AccountingRules.Trim(input.Note.Trim(), 500);
            var lines = new List<VoucherLineInput>
            {
                new() { AccountHeadId = receivedInto.Id, Debit = amount },
                new() { AccountHeadId = incomeAccount.Id, Credit = amount, Note = fund.Name }
            };

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var now = DateTime.Now;

                // The donor first: saving a new donor must not also flush a half-filled donation.
                Donation existing = null;
                if (input.Id != 0)
                {
                    existing = await _repo.GetDonationForUpdateAsync(input.Id);
                    if (existing == null) return AccountingResult.Fail("The donation was not found.");
                    if (existing.IsCancelled) return AccountingResult.Fail("This donation is cancelled and cannot be changed.");
                    if (!fund.IsActive && existing.DonationFundId != fund.Id) return AccountingResult.Fail("This fund is inactive.");
                }
                else if (!fund.IsActive)
                {
                    return AccountingResult.Fail("This fund is inactive.");
                }

                Donor donor;
                if (newDonor != null)
                {
                    donor = await NewDonorAsync(newDonor, user);
                    await _repo.SaveChangesAsync();
                }
                else
                {
                    donor = await _repo.GetDonorAsync(input.DonorId);
                    if (donor == null) return AccountingResult.Fail("Choose the donor.");
                    if (!donor.IsActive && existing?.DonorId != donor.Id) return AccountingResult.Fail("This donor is inactive.");
                }

                var donation = existing;
                if (donation == null)
                {
                    donation = new Donation
                    {
                        ReceiptNo = DonationRules.NextReceiptNo(input.DonationDate, await _repo.GetLastReceiptNoAsync(DonationRules.ReceiptPrefix(input.DonationDate))),
                        CreatedBy = user, CreatedAt = now
                    };
                    _repo.AddDonation(donation);
                }

                donation.DonationDate = input.DonationDate.Date;
                donation.DonorId = donor.Id;
                donation.DonationFundId = fund.Id;
                donation.Amount = amount;
                donation.Method = input.Method;
                donation.ReceivedIntoAccountId = receivedInto.Id;
                donation.ReferenceNo = reference;
                donation.Note = note;
                donation.EditedBy = user;
                donation.EditedAt = now;
                await _repo.SaveChangesAsync(); // gives a new donation its Id

                var narration = DonationRules.Narration(fund.Name, donor.Name, note);
                var voucherReference = reference == null ? donation.ReceiptNo : $"{donation.ReceiptNo} / {reference}";
                var voucher = donation.VoucherId.HasValue ? await _repo.GetVoucherForUpdateAsync(donation.VoucherId.Value) : null;
                if (voucher == null)
                {
                    voucher = await NewVoucherAsync(VoucherType.Receipt, donation.DonationDate, narration, voucherReference, lines,
                        VoucherSource.Donation, donation.Id, user, new Dictionary<string, string>());
                    await _repo.SaveChangesAsync();
                    donation.VoucherId = voucher.Id;
                }
                else
                {
                    voucher.VoucherDate = donation.DonationDate;
                    voucher.Narration = narration;
                    voucher.Reference = AccountingRules.Trim(voucherReference, 100);
                    ReplaceLines(voucher, lines);
                    voucher.EditedBy = user;
                    voucher.EditedAt = now;
                }
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(donation.Id);
            }, r => r.Ok);
        }

        public async Task<AccountingResult> CancelDonationAsync(int id, string reason, string user)
        {
            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason)) return AccountingResult.Fail("Enter why the donation is cancelled.");

            return await _repo.ExecuteInTransactionAsync(async () =>
            {
                var donation = await _repo.GetDonationForUpdateAsync(id);
                if (donation == null) return AccountingResult.Fail("The donation was not found.");
                if (donation.IsCancelled) return AccountingResult.Fail("This donation is already cancelled.");
                donation.IsCancelled = true;
                donation.CancelledAt = DateTime.Now;
                donation.CancelledBy = user;
                donation.CancelReason = AccountingRules.Trim(reason, 300);
                if (donation.VoucherId.HasValue)
                {
                    var voucher = await _repo.GetVoucherForUpdateAsync(donation.VoucherId.Value);
                    if (voucher != null && !voucher.IsCancelled) Cancel(voucher, "Donation cancelled: " + reason, user);
                }
                await _repo.SaveChangesAsync();
                return AccountingResult.Success(id);
            }, r => r.Ok);
        }

        // ---- Helpers -----------------------------------------------------------------------

        /// <summary>Adds a donor with the next donor ID (not yet saved).</summary>
        private async Task<Donor> NewDonorAsync(Donor input, string user)
        {
            var now = DateTime.Now;
            var donor = new Donor
            {
                Code = DonationRules.NextDonorCode(await _repo.GetLastDonorCodeAsync(DonationRules.DonorCodePrefix)),
                IsActive = true,
                CreatedBy = user, CreatedAt = now, EditedBy = user, EditedAt = now
            };
            CopyDonor(input, donor);
            _repo.AddDonor(donor);
            return donor;
        }

        private static void CopyDonor(Donor from, Donor to)
        {
            to.Name = from.Name;
            to.NameBangla = from.NameBangla;
            to.DonorType = from.DonorType;
            to.ContactPerson = from.ContactPerson;
            to.Phone = from.Phone;
            to.Email = from.Email;
            to.Address = from.Address;
            to.DonorSince = from.DonorSince;
            to.PriorDonations = from.PriorDonations;
            to.Note = from.Note;
        }
    }
}
