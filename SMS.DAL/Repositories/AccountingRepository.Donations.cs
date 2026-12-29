using Microsoft.EntityFrameworkCore;
using SMS.Entities.Donations;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public partial class AccountingRepository
    {
        // ---- Donors ----------------------------------------------------------------------

        public async Task<List<DonorListItem>> SearchDonorsAsync(DonorFilter filter)
        {
            filter ??= new DonorFilter();
            var donors = _context.Donors.AsQueryable();
            if (!filter.IncludeInactive) donors = donors.Where(d => d.IsActive);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim().ToLower();
                donors = donors.Where(d => d.Name.ToLower().Contains(s)
                    || (d.NameBangla != null && d.NameBangla.Contains(filter.Search.Trim()))
                    || d.Code.ToLower().Contains(s)
                    || (d.Phone != null && d.Phone.Contains(s))
                    || (d.ContactPerson != null && d.ContactPerson.ToLower().Contains(s)));
            }

            var rows = await donors.OrderBy(d => d.Name).Select(d => new DonorListItem
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name,
                NameBangla = d.NameBangla,
                DonorType = d.DonorType,
                Phone = d.Phone,
                Address = d.Address,
                IsActive = d.IsActive,
                PriorDonations = d.PriorDonations
            }).ToListAsync();
            if (rows.Count == 0) return rows;

            // Totals in one grouped query (no per-donor round trips).
            var ids = rows.Select(r => r.Id).ToList();
            var totals = await _context.Donations
                .Where(x => !x.IsCancelled && ids.Contains(x.DonorId))
                .GroupBy(x => x.DonorId)
                .Select(g => new { DonorId = g.Key, Count = g.Count(), Total = g.Sum(x => x.Amount), Last = g.Max(x => x.DonationDate) })
                .ToListAsync();
            var byDonor = totals.ToDictionary(t => t.DonorId);
            foreach (var r in rows)
            {
                if (!byDonor.TryGetValue(r.Id, out var t)) continue;
                r.DonationCount = t.Count;
                r.RecordedTotal = t.Total;
                r.LastDonationDate = t.Last;
            }
            return rows;
        }

        public Task<List<Donor>> GetDonorsAsync() => _context.Donors.OrderBy(d => d.Name).ToListAsync();

        public Task<Donor> GetDonorAsync(int id) => _context.Donors.FirstOrDefaultAsync(d => d.Id == id);

        public Task<Donor> GetDonorForUpdateAsync(int id) => _context.Donors.AsTracking().FirstOrDefaultAsync(d => d.Id == id);

        public Task<string> GetLastDonorCodeAsync(string prefix) =>
            _context.Donors.Where(d => d.Code.StartsWith(prefix))
                .OrderByDescending(d => d.Code.Length).ThenByDescending(d => d.Code)
                .Select(d => d.Code).FirstOrDefaultAsync();

        public Task<bool> DonorExistsAsync(string name, string phone, int exceptId)
        {
            var n = name.ToLower();
            return _context.Donors.AnyAsync(d => d.Id != exceptId && d.Name.ToLower() == n
                && (phone == null ? d.Phone == null : d.Phone == phone));
        }

        public Task<bool> DonorIsUsedAsync(int id) => _context.Donations.AnyAsync(d => d.DonorId == id);

        public void AddDonor(Donor donor) => _context.Donors.Add(donor);

        public void RemoveDonor(Donor donor) => _context.Donors.Remove(donor);

        // ---- Funds -----------------------------------------------------------------------

        public Task<List<DonationFund>> GetDonationFundsAsync() =>
            _context.DonationFunds.Include(f => f.AccountHead).OrderBy(f => f.Name).ToListAsync();

        public Task<DonationFund> GetDonationFundAsync(int id) =>
            _context.DonationFunds.Include(f => f.AccountHead).FirstOrDefaultAsync(f => f.Id == id);

        public Task<DonationFund> GetDonationFundForUpdateAsync(int id) =>
            _context.DonationFunds.AsTracking().FirstOrDefaultAsync(f => f.Id == id);

        public Task<bool> DonationFundNameExistsAsync(string name, int exceptId)
        {
            var n = name.ToLower();
            return _context.DonationFunds.AnyAsync(f => f.Name.ToLower() == n && f.Id != exceptId);
        }

        public Task<bool> DonationFundIsUsedAsync(int id) => _context.Donations.AnyAsync(d => d.DonationFundId == id);

        public void AddDonationFund(DonationFund fund) => _context.DonationFunds.Add(fund);

        public void RemoveDonationFund(DonationFund fund) => _context.DonationFunds.Remove(fund);

        // ---- Donations -------------------------------------------------------------------

        public async Task<List<DonationListItem>> SearchDonationsAsync(DonationFilter filter)
        {
            filter ??= new DonationFilter();
            var query = _context.Donations.AsQueryable();
            if (filter.From.HasValue) query = query.Where(d => d.DonationDate >= filter.From.Value.Date);
            if (filter.To.HasValue)
            {
                var end = filter.To.Value.Date.AddDays(1);
                query = query.Where(d => d.DonationDate < end);
            }
            if (filter.DonorId.HasValue) query = query.Where(d => d.DonorId == filter.DonorId.Value);
            if (filter.DonationFundId.HasValue) query = query.Where(d => d.DonationFundId == filter.DonationFundId.Value);
            if (!filter.IncludeCancelled) query = query.Where(d => !d.IsCancelled);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var raw = filter.Search.Trim();
                var s = raw.ToLower();
                query = query.Where(d => d.ReceiptNo.ToLower().Contains(s)
                    || d.Donor.Name.ToLower().Contains(s)
                    || (d.Donor.NameBangla != null && d.Donor.NameBangla.Contains(raw))
                    || d.Donor.Code.ToLower().Contains(s)
                    || (d.Donor.Phone != null && d.Donor.Phone.Contains(s))
                    || (d.ReferenceNo != null && d.ReferenceNo.ToLower().Contains(s))
                    || (d.Note != null && d.Note.ToLower().Contains(s)));
            }

            return await query
                .OrderByDescending(d => d.DonationDate).ThenByDescending(d => d.Id)
                .Take(filter.Take > 0 ? filter.Take : 1000)
                .Select(d => new DonationListItem
                {
                    Id = d.Id,
                    ReceiptNo = d.ReceiptNo,
                    DonationDate = d.DonationDate,
                    DonorId = d.DonorId,
                    DonorCode = d.Donor.Code,
                    DonorName = d.Donor.Name,
                    DonorPhone = d.Donor.Phone,
                    DonationFundId = d.DonationFundId,
                    FundName = d.DonationFund.Name,
                    Amount = d.Amount,
                    Method = d.Method,
                    ReceivedIntoName = d.ReceivedIntoAccount.Name,
                    ReferenceNo = d.ReferenceNo,
                    Note = d.Note,
                    VoucherId = d.VoucherId,
                    VoucherNo = d.Voucher != null ? d.Voucher.VoucherNo : null,
                    IsCancelled = d.IsCancelled
                })
                .ToListAsync();
        }

        public Task<Donation> GetDonationAsync(int id) =>
            _context.Donations
                .Include(d => d.Donor).Include(d => d.DonationFund).Include(d => d.ReceivedIntoAccount).Include(d => d.Voucher)
                .FirstOrDefaultAsync(d => d.Id == id);

        public Task<Donation> GetDonationForUpdateAsync(int id) =>
            _context.Donations.AsTracking().FirstOrDefaultAsync(d => d.Id == id);

        public Task<string> GetLastReceiptNoAsync(string prefix) =>
            _context.Donations.Where(d => d.ReceiptNo.StartsWith(prefix))
                .OrderByDescending(d => d.ReceiptNo.Length).ThenByDescending(d => d.ReceiptNo)
                .Select(d => d.ReceiptNo).FirstOrDefaultAsync();

        public void AddDonation(Donation donation) => _context.Donations.Add(donation);
    }
}
