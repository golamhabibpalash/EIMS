using SMS.DAL.Contracts.Base;
using SMS.Entities;
using SMS.Entities.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.DAL.Contracts
{
    /// <summary>Signatures printed on documents (Admin › Institute › Signatures).</summary>
    public interface IReportSignatureRepository : IRepository<ReportSignature>
    {
        Task<List<ReportSignature>> GetListAsync();
        Task<ReportSignature> GetActiveAsync(SignatureDocument document);

        /// <summary>Saves the signature (new when Id is 0) and, when it is active, switches off the other signatures of its document, in one save.</summary>
        Task<ReportSignature> SaveAsync(ReportSignature signature);
    }
}
