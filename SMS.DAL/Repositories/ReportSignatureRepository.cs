using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Enums;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.DAL.Repositories
{
    public class ReportSignatureRepository : Repository<ReportSignature>, IReportSignatureRepository
    {
        public ReportSignatureRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Task<List<ReportSignature>> GetListAsync() =>
            _context.ReportSignatures.OrderBy(s => s.Document).ThenByDescending(s => s.IsActive).ThenBy(s => s.Title).ToListAsync();

        public Task<ReportSignature> GetActiveAsync(SignatureDocument document) =>
            _context.ReportSignatures.Where(s => s.Document == document && s.IsActive)
                .OrderByDescending(s => s.EditedAt).ThenByDescending(s => s.Id).FirstOrDefaultAsync();

        public async Task<ReportSignature> SaveAsync(ReportSignature signature)
        {
            ReportSignature row;
            if (signature.Id == 0)
            {
                row = signature;
                _context.ReportSignatures.Add(row);
            }
            else
            {
                row = await _context.ReportSignatures.AsTracking().FirstOrDefaultAsync(s => s.Id == signature.Id);
                if (row == null) return null;
                row.Document = signature.Document;
                row.Title = signature.Title;
                row.SignerName = signature.SignerName;
                row.ImageFile = signature.ImageFile;
                row.IsActive = signature.IsActive;
                row.EditedBy = signature.EditedBy;
                row.EditedAt = signature.EditedAt;
                row.MACAddress = signature.MACAddress;
            }

            if (row.IsActive)
            {
                var others = await _context.ReportSignatures.AsTracking()
                    .Where(s => s.Document == row.Document && s.IsActive && s.Id != row.Id).ToListAsync();
                foreach (var other in others)
                {
                    other.IsActive = false;
                    other.EditedBy = row.EditedBy;
                    other.EditedAt = row.EditedAt;
                }
            }

            await _context.SaveChangesAsync();
            return row;
        }
    }
}
