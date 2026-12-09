using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.DAL.Contracts.Base;
using SMS.Entities.Evaluation;

namespace SMS.DAL.Contracts.Evaluation
{
    public interface IEvaluationPublicationRepository : IRepository<EvaluationPublication>
    {
        Task<List<EvaluationPublication>> GetPublicationsAsync(bool publishedOnly);
        Task<EvaluationPublication> GetWithItemsAsync(int publicationId);

        /// <summary>Published publications visible to the given audience level or lower (for public/portal reads).</summary>
        Task<List<EvaluationPublication>> GetVisiblePublicationsAsync(int maxAudienceValue);

        Task AddWithItemsAsync(EvaluationPublication publication);
    }
}
