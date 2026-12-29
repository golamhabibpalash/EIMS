using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SMS.BLL.Managers.Accounting;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities.Accounting;
using SMS.Entities.Donations;
using Xunit;

namespace SMS.Tests.Accounting
{
    /// <summary>Finance › Donations: donors, funds, donations and the receipt vouchers they post.</summary>
    public class DonationTests
    {
        private const int Cash = 1, Bank = 2, DonationIncome = 3, Rent = 4, Fees = 5;
        private const int GeneralFund = 1, OldFund = 2;
        private const string User = "tester";
        private static readonly DateTime Today = new(2026, 12, 29);

        private readonly ApplicationDbContext _db;
        private readonly AccountingManager _manager;

        public DonationTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options);

            _db.AccountHeads.AddRange(
                Account(Cash, "1001", "Cash in Hand", AccountType.Asset, cash: true),
                Account(Bank, "1002", "Bank Account", AccountType.Asset, cash: true),
                Account(DonationIncome, "4101", "Donations & Grants", AccountType.Income),
                Account(Rent, "5002", "Rent", AccountType.Expense),
                Account(Fees, "4001", "Student Fees", AccountType.Income));
            _db.DonationFunds.AddRange(
                new DonationFund { Id = GeneralFund, Name = "General Donation", AccountHeadId = DonationIncome, IsActive = true },
                new DonationFund { Id = OldFund, Name = "Old Fund", AccountHeadId = DonationIncome, IsActive = false });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            _manager = new AccountingManager(new AccountingRepository(_db));
        }

        private static AccountHead Account(int id, string code, string name, AccountType type, bool cash = false) =>
            new() { Id = id, Code = code, Name = name, AccountType = type, IsCashOrBank = cash, IsActive = true };

        private static Donation Gift(decimal amount, int donorId = 0, int fund = GeneralFund, int into = Cash, DateTime? date = null) => new()
        {
            DonationDate = date ?? Today,
            DonorId = donorId,
            DonationFundId = fund,
            Amount = amount,
            Method = DonationMethod.Cash,
            ReceivedIntoAccountId = into
        };

        private async Task<int> AddDonorAsync(string name = "Rahim Uddin", string phone = "01711-111111", decimal prior = 0)
        {
            var r = await _manager.SaveDonorAsync(new Donor { Name = name, Phone = phone, PriorDonations = prior }, Today, User);
            Assert.True(r.Ok, r.Error);
            return r.Id;
        }

        // ---- Rules ---------------------------------------------------------------------

        [Fact]
        public void Numbers_FollowTheLastOne()
        {
            Assert.Equal("D-00001", DonationRules.NextDonorCode(null));
            Assert.Equal("D-00043", DonationRules.NextDonorCode("D-00042"));
            Assert.Equal("DON-2026-00001", DonationRules.NextReceiptNo(Today, null));
            Assert.Equal("DON-2026-00008", DonationRules.NextReceiptNo(Today, "DON-2026-00007"));
        }

        [Theory]
        [InlineData(" 01711-111 111 ", "01711111111")]
        [InlineData("+880 1711 111111", "+8801711111111")]
        [InlineData("  ", null)]
        [InlineData("n/a", null)]
        public void Phone_IsNormalised(string input, string expected) => Assert.Equal(expected, DonationRules.NormalisePhone(input));

        [Fact]
        public void Donor_Validation()
        {
            Donor D(Action<Donor> change) { var d = new Donor { Name = "A", DonorType = DonorType.Individual }; change(d); DonationRules.Normalise(d); return d; }
            Assert.Null(DonationRules.ValidateDonor(D(_ => { }), Today));
            Assert.Equal("Enter the donor's name.", DonationRules.ValidateDonor(D(d => d.Name = "  "), Today));
            Assert.Equal("Enter a valid email address.", DonationRules.ValidateDonor(D(d => d.Email = "nope"), Today));
            Assert.Equal("The amount given before cannot be negative.", DonationRules.ValidateDonor(D(d => d.PriorDonations = -1), Today));
            Assert.Equal("The donor-since date cannot be in the future.", DonationRules.ValidateDonor(D(d => d.DonorSince = Today.AddDays(1)), Today));
            Assert.Equal("Enter a valid phone number.", DonationRules.ValidateDonor(D(d => d.Phone = "123"), Today));
        }

        // ---- Donors --------------------------------------------------------------------

        [Fact]
        public async Task Donors_GetCodes_AndDuplicatesAreRefused()
        {
            var first = await AddDonorAsync();
            var second = await AddDonorAsync("Karim Ltd", null);
            Assert.Equal("D-00001", (await _manager.GetDonorAsync(first)).Code);
            Assert.Equal("D-00002", (await _manager.GetDonorAsync(second)).Code);
            Assert.Equal("01711111111", (await _manager.GetDonorAsync(first)).Phone);

            var dup = await _manager.SaveDonorAsync(new Donor { Name = "rahim uddin", Phone = "01711111111" }, Today, User);
            Assert.False(dup.Ok);
            Assert.Equal("A donor with this name and phone already exists.", dup.Error);
        }

        // ---- Funds ---------------------------------------------------------------------

        [Fact]
        public async Task Fund_WithoutAccount_GetsItsOwnIncomeAccount()
        {
            var r = await _manager.SaveFundAsync(new DonationFund { Name = "Zakat" }, User);
            Assert.True(r.Ok, r.Error);
            var fund = (await _manager.GetFundsAsync()).Single(f => f.Id == r.Id);
            Assert.Equal("Zakat", fund.AccountHead.Name);
            Assert.Equal(AccountType.Income, fund.AccountHead.AccountType);
            Assert.Equal("4102", fund.AccountHead.Code);

            var wrong = await _manager.SaveFundAsync(new DonationFund { Name = "Building", AccountHeadId = Rent }, User);
            Assert.Equal("Choose an income account.", wrong.Error);
        }

        // ---- Donations -----------------------------------------------------------------

        [Fact]
        public async Task NewDonor_AndDonation_PostAReceiptVoucher()
        {
            var r = await _manager.SaveDonationAsync(Gift(5000), new Donor { Name = "Salma Begum", Phone = "01811222333" }, Today, User);
            Assert.True(r.Ok, r.Error);

            var donation = await _manager.GetDonationAsync(r.Id);
            Assert.Equal("DON-2026-00001", donation.ReceiptNo);
            Assert.Equal("D-00001", donation.Donor.Code);
            Assert.Equal("Salma Begum", donation.Donor.Name);

            var voucher = await _manager.GetVoucherAsync(donation.VoucherId.Value);
            Assert.Equal(VoucherType.Receipt, voucher.VoucherType);
            Assert.Equal(VoucherSource.Donation, voucher.Source);
            Assert.Equal(donation.Id, voucher.SourceId);
            Assert.Equal(5000, voucher.Amount);
            Assert.Contains(voucher.Lines, l => l.AccountHeadId == Cash && l.Debit == 5000);
            Assert.Contains(voucher.Lines, l => l.AccountHeadId == DonationIncome && l.Credit == 5000);
            Assert.Equal("Donation (General Donation) from Salma Begum", voucher.Narration);
            Assert.Equal("DON-2026-00001", voucher.Reference);

            var tb = await _manager.GetTrialBalanceAsync(Today);
            Assert.Equal(5000, tb.Rows.Single(x => x.Account.Id == DonationIncome).Credit);
        }

        [Fact]
        public async Task ExistingDonor_SecondDonation_NextReceiptNo_AndTotals()
        {
            var donor = await AddDonorAsync(prior: 20000);
            Assert.True((await _manager.SaveDonationAsync(Gift(1000, donor), null, Today, User)).Ok);
            var second = await _manager.SaveDonationAsync(Gift(2500, donor, into: Bank), null, Today, User);
            Assert.True(second.Ok, second.Error);
            Assert.Equal("DON-2026-00002", (await _manager.GetDonationAsync(second.Id)).ReceiptNo);

            var row = (await _manager.SearchDonorsAsync(new DonorFilter())).Single();
            Assert.Equal(2, row.DonationCount);
            Assert.Equal(3500, row.RecordedTotal);
            Assert.Equal(23500, row.LifetimeTotal);
        }

        [Fact]
        public async Task Edit_UpdatesTheSameVoucher()
        {
            var donor = await AddDonorAsync();
            var r = await _manager.SaveDonationAsync(Gift(1000, donor), null, Today, User);
            var before = await _manager.GetDonationAsync(r.Id);
            var zakat = (await _manager.SaveFundAsync(new DonationFund { Name = "Zakat" }, User)).Id;

            var edit = Gift(1200, donor, fund: zakat, into: Bank);
            edit.Id = r.Id;
            edit.ReferenceNo = "CHQ-77";
            var e = await _manager.SaveDonationAsync(edit, null, Today, User);
            Assert.True(e.Ok, e.Error);

            var after = await _manager.GetDonationAsync(r.Id);
            Assert.Equal(before.VoucherId, after.VoucherId);
            Assert.Equal(before.ReceiptNo, after.ReceiptNo);
            var voucher = await _manager.GetVoucherAsync(after.VoucherId.Value);
            Assert.Equal(1200, voucher.Amount);
            Assert.Equal(2, voucher.Lines.Count);
            Assert.Contains(voucher.Lines, l => l.AccountHeadId == Bank && l.Debit == 1200);
            Assert.Contains(voucher.Lines, l => l.AccountHeadId == after.DonationFund.AccountHeadId && l.Credit == 1200);
            Assert.Equal("DON-2026-00001 / CHQ-77", voucher.Reference);
            Assert.Single(_db.Vouchers.ToList());
        }

        [Fact]
        public async Task Cancel_CancelsDonationAndVoucher_AndLeavesTheBooks()
        {
            var donor = await AddDonorAsync();
            var r = await _manager.SaveDonationAsync(Gift(900, donor), null, Today, User);

            Assert.Equal("Enter why the donation is cancelled.", (await _manager.CancelDonationAsync(r.Id, " ", User)).Error);
            Assert.True((await _manager.CancelDonationAsync(r.Id, "Wrong amount", User)).Ok);

            var d = await _manager.GetDonationAsync(r.Id);
            Assert.True(d.IsCancelled);
            Assert.Equal("Wrong amount", d.CancelReason);
            Assert.True((await _manager.GetVoucherAsync(d.VoucherId.Value)).IsCancelled);
            Assert.DoesNotContain((await _manager.GetTrialBalanceAsync(Today)).Rows, x => x.Account.Id == DonationIncome);

            var edit = Gift(900, donor);
            edit.Id = r.Id;
            Assert.Equal("This donation is cancelled and cannot be changed.", (await _manager.SaveDonationAsync(edit, null, Today, User)).Error);
            Assert.Equal(0, (await _manager.SearchDonorsAsync(new DonorFilter())).Single().RecordedTotal);

            // The receipt number stays used.
            var next = await _manager.SaveDonationAsync(Gift(100, donor), null, Today, User);
            Assert.Equal("DON-2026-00002", (await _manager.GetDonationAsync(next.Id)).ReceiptNo);
        }

        [Fact]
        public async Task Donation_Validation()
        {
            var donor = await AddDonorAsync();
            Assert.Equal("The donation date cannot be in the future.", (await _manager.SaveDonationAsync(Gift(10, donor, date: Today.AddDays(1)), null, Today, User)).Error);
            Assert.Equal("Enter an amount greater than zero.", (await _manager.SaveDonationAsync(Gift(0, donor), null, Today, User)).Error);
            Assert.Equal("Choose the cash or bank account the money was received into.", (await _manager.SaveDonationAsync(Gift(10, donor, into: Rent), null, Today, User)).Error);
            Assert.Equal("This fund is inactive.", (await _manager.SaveDonationAsync(Gift(10, donor, fund: OldFund), null, Today, User)).Error);
            Assert.Equal("Choose the donor.", (await _manager.SaveDonationAsync(Gift(10, 999), null, Today, User)).Error);
            var dup = await _manager.SaveDonationAsync(Gift(10), new Donor { Name = "Rahim Uddin", Phone = "01711111111" }, Today, User);
            Assert.Equal("A donor with this name and phone already exists. Choose the donor from the list.", dup.Error);
            Assert.Empty(_db.Donations.ToList());
            Assert.Empty(_db.Vouchers.ToList());
        }

        [Fact]
        public async Task UsedFundAndDonor_CannotBeDeleted()
        {
            var donor = await AddDonorAsync();
            var unused = await AddDonorAsync("Nobody", null);
            await _manager.SaveDonationAsync(Gift(10, donor), null, Today, User);

            Assert.False((await _manager.DeleteFundAsync(GeneralFund)).Ok);
            Assert.True((await _manager.DeleteFundAsync(OldFund)).Ok);
            Assert.False((await _manager.DeleteDonorAsync(donor)).Ok);
            Assert.True((await _manager.DeleteDonorAsync(unused)).Ok);
        }

        [Fact]
        public async Task Search_FiltersByFundDonorAndText()
        {
            var a = await AddDonorAsync();
            var b = await AddDonorAsync("Karim Traders", "01999888777");
            var zakat = (await _manager.SaveFundAsync(new DonationFund { Name = "Zakat" }, User)).Id;
            await _manager.SaveDonationAsync(Gift(100, a), null, Today, User);
            Assert.True((await _manager.SaveDonationAsync(Gift(200, b, fund: zakat, date: Today.AddDays(-40)), null, Today, User)).Ok);

            Assert.Single(await _manager.SearchDonationsAsync(new DonationFilter { DonationFundId = zakat }));
            Assert.Single(await _manager.SearchDonationsAsync(new DonationFilter { DonorId = a }));
            Assert.Single(await _manager.SearchDonationsAsync(new DonationFilter { Search = "karim" }));
            Assert.Single(await _manager.SearchDonationsAsync(new DonationFilter { Search = "01999" }));
            Assert.Single(await _manager.SearchDonationsAsync(new DonationFilter { From = Today.AddDays(-7), To = Today }));
        }
    }
}
