using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities;
using SMS.Entities.Donations;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Accounting
{
    /// <summary>Labels shared by the Finance › Donations screens (English keys, translated in the views).</summary>
    public static class DonationText
    {
        public static string Method(DonationMethod method) => method switch
        {
            DonationMethod.Cash => "Cash",
            DonationMethod.Cheque => "Cheque",
            DonationMethod.BankTransfer => "Bank transfer",
            DonationMethod.MobileBanking => "Mobile banking",
            _ => "Other"
        };

        public static string Type(DonorType type) => type == DonorType.Organization ? "Organization" : "Individual";

        public static IEnumerable<DonationMethod> Methods => new[]
        {
            DonationMethod.Cash, DonationMethod.Cheque, DonationMethod.BankTransfer, DonationMethod.MobileBanking, DonationMethod.Other
        };
    }

    // ---- Donations ------------------------------------------------------------------------

    public class DonationIndexVM
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int? DonationFundId { get; set; }
        public string Search { get; set; }
        public List<DonationListItem> Donations { get; set; } = new();
        public List<DonationFund> Funds { get; set; } = new();
        public DonationFormVM Form { get; set; }
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanCancel { get; set; }
    }

    public class DonationFormVM
    {
        public int Id { get; set; }

        [Display(Name = "Date")]
        public DateTime DonationDate { get; set; }

        /// <summary>True when the giver is new: the NewDonor* fields create the donor in the same save.</summary>
        public bool IsNewDonor { get; set; }

        /// <summary>Nullable: the list is empty when a new donor is typed instead.</summary>
        [Display(Name = "Donor")]
        public int? DonorId { get; set; }

        [StringLength(150), Display(Name = "Donor Name")]
        public string NewDonorName { get; set; }

        [StringLength(20), Display(Name = "Phone")]
        public string NewDonorPhone { get; set; }

        [StringLength(300), Display(Name = "Address")]
        public string NewDonorAddress { get; set; }

        [Display(Name = "Donor Type")]
        public DonorType NewDonorType { get; set; } = DonorType.Individual;

        [Display(Name = "Fund / Purpose")]
        public int? DonationFundId { get; set; }

        [Display(Name = "Amount")]
        public decimal Amount { get; set; }

        [Display(Name = "Received By")]
        public DonationMethod Method { get; set; } = DonationMethod.Cash;

        [Display(Name = "Received Into")]
        public int ReceivedIntoAccountId { get; set; }

        [StringLength(100), Display(Name = "Cheque / Transaction No")]
        public string ReferenceNo { get; set; }

        [StringLength(500), Display(Name = "Note")]
        public string Note { get; set; }

        // Shown on the edit page only.
        public string ReceiptNo { get; set; }
        public int? VoucherId { get; set; }
        public string VoucherNo { get; set; }

        public List<Donor> Donors { get; set; } = new();
        public List<DonationFund> Funds { get; set; } = new();
        public SelectList ReceivedIntoAccounts { get; set; }
    }

    public class DonationReceiptVM
    {
        public Donation Donation { get; set; }
        public Institute Institute { get; set; }
        public string InstituteName { get; set; }
        public string AmountInWords { get; set; }
    }

    // ---- Donors ---------------------------------------------------------------------------

    public class DonorIndexVM
    {
        public string Search { get; set; }
        public bool IncludeInactive { get; set; }
        public List<DonorListItem> Donors { get; set; } = new();
        public bool CanManage { get; set; }
        public bool CanRecord { get; set; }
    }

    public class DonorFormVM
    {
        public int Id { get; set; }
        public string Code { get; set; }

        [Required(ErrorMessage = "Enter the donor's name."), StringLength(150), Display(Name = "Donor Name")]
        public string Name { get; set; }

        [StringLength(150), Display(Name = "Donor Name (Bangla)")]
        public string NameBangla { get; set; }

        [Display(Name = "Donor Type")]
        public DonorType DonorType { get; set; } = DonorType.Individual;

        [StringLength(150), Display(Name = "Contact Person")]
        public string ContactPerson { get; set; }

        [StringLength(20), Display(Name = "Phone")]
        public string Phone { get; set; }

        [StringLength(150), Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(300), Display(Name = "Address")]
        public string Address { get; set; }

        [Display(Name = "Donor Since")]
        public DateTime? DonorSince { get; set; }

        [Display(Name = "Given Before (not in books)")]
        public decimal PriorDonations { get; set; }

        [StringLength(500), Display(Name = "Note")]
        public string Note { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    public class DonorDetailsVM
    {
        public Donor Donor { get; set; }
        public List<DonationListItem> Donations { get; set; } = new();
        public decimal RecordedTotal { get; set; }
        public decimal LifetimeTotal => (Donor?.PriorDonations ?? 0) + RecordedTotal;
        public bool CanManage { get; set; }
        public bool CanRecord { get; set; }
    }

    // ---- Setup (funds) --------------------------------------------------------------------

    public class DonationFundIndexVM
    {
        public List<DonationFund> Funds { get; set; } = new();
        public DonationFundFormVM Form { get; set; } = new();
        public SelectList IncomeAccounts { get; set; }
    }

    public class DonationFundFormVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Enter the fund name."), StringLength(100), Display(Name = "Fund / Purpose")]
        public string Name { get; set; }

        [StringLength(300), Display(Name = "Description")]
        public string Description { get; set; }

        [Display(Name = "Income Account")]
        public int AccountHeadId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
