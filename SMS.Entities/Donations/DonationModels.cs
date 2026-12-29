using System;

namespace SMS.Entities.Donations
{
    /// <summary>A row of the donor list, with what the donor has given through the books.</summary>
    public class DonorListItem
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string NameBangla { get; set; }
        public DonorType DonorType { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public decimal PriorDonations { get; set; }
        /// <summary>Donations recorded here (cancelled ones left out).</summary>
        public int DonationCount { get; set; }
        public decimal RecordedTotal { get; set; }
        public DateTime? LastDonationDate { get; set; }
        public decimal LifetimeTotal => PriorDonations + RecordedTotal;
    }

    public class DonorFilter
    {
        public string Search { get; set; }
        public bool IncludeInactive { get; set; }
    }

    /// <summary>A row of the donation list.</summary>
    public class DonationListItem
    {
        public int Id { get; set; }
        public string ReceiptNo { get; set; }
        public DateTime DonationDate { get; set; }
        public int DonorId { get; set; }
        public string DonorCode { get; set; }
        public string DonorName { get; set; }
        public string DonorPhone { get; set; }
        public int DonationFundId { get; set; }
        public string FundName { get; set; }
        public decimal Amount { get; set; }
        public DonationMethod Method { get; set; }
        public string ReceivedIntoName { get; set; }
        public string ReferenceNo { get; set; }
        public string Note { get; set; }
        public int? VoucherId { get; set; }
        public string VoucherNo { get; set; }
        public bool IsCancelled { get; set; }
    }

    public class DonationFilter
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? DonorId { get; set; }
        public int? DonationFundId { get; set; }
        public string Search { get; set; }
        public bool IncludeCancelled { get; set; } = true;
        public int Take { get; set; } = 1000;
    }
}
