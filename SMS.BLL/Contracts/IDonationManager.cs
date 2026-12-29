using SMS.Entities.Accounting;
using SMS.Entities.Donations;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>
    /// Finance › Donations: donors, donation funds (setup) and the donations themselves. Every donation
    /// posts a Receipt voucher (debit the cash / bank it was received into, credit the fund's income
    /// account) in the same transaction. Writes return an <see cref="AccountingResult"/> whose Error is an
    /// English key for the screen to translate.
    /// </summary>
    public interface IDonationManager
    {
        // Donors
        Task<List<DonorListItem>> SearchDonorsAsync(DonorFilter filter);
        Task<List<Donor>> GetDonorsAsync();
        Task<Donor> GetDonorAsync(int id);
        /// <summary>Creates (with the next donor ID) or updates a donor.</summary>
        Task<AccountingResult> SaveDonorAsync(Donor input, DateTime today, string user);
        /// <summary>Only a donor with no donations can be deleted; otherwise mark it inactive.</summary>
        Task<AccountingResult> DeleteDonorAsync(int id);

        // Funds (setup)
        Task<List<DonationFund>> GetFundsAsync();
        /// <summary>Creates or updates a fund. With no income account chosen, an income account of the same name is created.</summary>
        Task<AccountingResult> SaveFundAsync(DonationFund input, string user);
        Task<AccountingResult> DeleteFundAsync(int id);

        // Donations
        Task<List<DonationListItem>> SearchDonationsAsync(DonationFilter filter);
        Task<Donation> GetDonationAsync(int id);
        /// <summary>
        /// Records (or corrects) a donation and its receipt voucher. Pass <paramref name="newDonor"/> to add the
        /// donor in the same save (someone giving for the first time); otherwise <c>input.DonorId</c> is used.
        /// </summary>
        Task<AccountingResult> SaveDonationAsync(Donation input, Donor newDonor, DateTime today, string user);
        /// <summary>Cancels a donation and its voucher. Nothing is deleted; the receipt number stays used.</summary>
        Task<AccountingResult> CancelDonationAsync(int id, string reason, string user);
    }
}
