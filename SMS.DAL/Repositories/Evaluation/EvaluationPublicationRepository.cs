using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Contracts.Evaluation;
using SMS.DAL.Repositories.Base;
using SMS.DB;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Repositories.Evaluation
{
    public class EvaluationPublicationRepository : Repository<EvaluationPublication>, IEvaluationPublicationRepository
    {
        public EvaluationPublicationRepository(ApplicationDbContext context) : base(context) { }

        public Task<List<EvaluationPublication>> GetPublicationsAsync(bool publishedOnly) =>
            _context.EvaluationPublications
                .Where(p => !publishedOnly || p.IsPublished)
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month ?? 0).ThenByDescending(p => p.Id)
                .ToListAsync();

        public Task<EvaluationPublication> GetWithItemsAsync(int publicationId) =>
            _context.EvaluationPublications
                .Include(p => p.Items.OrderBy(i => i.Rank))
                .Include(p => p.AcademicSession)
                .FirstOrDefaultAsync(p => p.Id == publicationId);

        public Task<List<EvaluationPublication>> GetVisiblePublicationsAsync(int maxAudienceValue) =>
            _context.EvaluationPublications
                .Where(p => p.IsPublished && p.Audience <= maxAudienceValue)
                .OrderByDescending(p => p.Year).ThenByDescending(p => p.Month ?? 0).ThenByDescending(p => p.Id)
                .ToListAsync();

        public async Task AddWithItemsAsync(EvaluationPublication publication)
        {
            await _context.EvaluationPublications.AddAsync(publication);
            await _context.SaveChangesAsync();
        }
    }
}
