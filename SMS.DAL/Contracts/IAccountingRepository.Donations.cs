using SMS.Entities.Donations;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>Finance › Donations: donors, funds and donations. Shares the accounting context so a donation and its voucher save in one transaction.</summary>
    public partial interface IAccountingRepository
    {
        // Donors
        Task<List<DonorListItem>> SearchDonorsAsync(DonorFilter filter);
        Task<List<Donor>> GetDonorsAsync();
        Task<Donor> GetDonorAsync(int id);
        Task<Donor> GetDonorForUpdateAsync(int id);
        Task<string> GetLastDonorCodeAsync(string prefix);
        /// <summary>Another donor with this name and phone (the usual sign of a duplicate).</summary>
        Task<bool> DonorExistsAsync(string name, string phone, int exceptId);
        Task<bool> DonorIsUsedAsync(int id);
        void AddDonor(Donor donor);
        void RemoveDonor(Donor donor);

        // Funds
        Task<List<DonationFund>> GetDonationFundsAsync();
        Task<DonationFund> GetDonationFundAsync(int id);
        Task<DonationFund> GetDonationFundForUpdateAsync(int id);
        Task<bool> DonationFundNameExistsAsync(string name, int exceptId);
        Task<bool> DonationFundIsUsedAsync(int id);
        void AddDonationFund(DonationFund fund);
        void RemoveDonationFund(DonationFund fund);

        // Donations
        Task<List<DonationListItem>> SearchDonationsAsync(DonationFilter filter);
        Task<Donation> GetDonationAsync(int id);
        Task<Donation> GetDonationForUpdateAsync(int id);
        Task<string> GetLastReceiptNoAsync(string prefix);
        void AddDonation(Donation donation);
    }
}
