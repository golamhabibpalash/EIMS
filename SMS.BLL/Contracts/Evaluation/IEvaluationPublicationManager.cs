using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SMS.BLL.Managers.Evaluation;
using SMS.Entities.Evaluation;

namespace SMS.BLL.Contracts.Evaluation
{
    public interface IEvaluationPublicationManager
    {
        Task<List<EvaluationPublication>> GetPublicationsAsync(bool publishedOnly);
        Task<EvaluationPublication> GetWithItemsAsync(int publicationId);

        /// <summary>Publications visible to the given audience level or below, published and past their go-live time.</summary>
        Task<List<EvaluationPublication>> GetVisibleAsync(int maxAudienceValue, DateTime now);

        /// <summary>Builds an immutable publication snapshot from an APPROVED monthly period's results.</summary>
        Task<EvaluationOperationResult> CreateFromMonthlyAsync(EvaluationPublicationRequest request, string userId, DateTime now);

        /// <summary>Builds an immutable publication snapshot from aggregated yearly results.</summary>
        Task<EvaluationOperationResult> CreateFromYearlyAsync(EvaluationPublicationRequest request, string userId, DateTime now);

        Task<EvaluationOperationResult> PublishAsync(int publicationId, string userId, DateTime now);
        Task<EvaluationOperationResult> UnpublishAsync(int publicationId, string userId, DateTime now);
    }
}
