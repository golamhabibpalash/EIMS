using SMS.BLL.Contracts.Base;
using SMS.BLL.Managers;
using SMS.Entities;
using SMS.Entities.Enums;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS.BLL.Contracts
{
    /// <summary>Signatures printed on documents (Admin › Institute › Signatures).</summary>
    public interface IReportSignatureManager : IManager<ReportSignature>
    {
        Task<List<ReportSignature>> GetListAsync();

        /// <summary>The signature printed on the document, or null when none is active.</summary>
        Task<ReportSignature> GetActiveAsync(SignatureDocument document);

        /// <summary>
        /// Checks and saves a signature. An active signature switches off the other signatures of the
        /// same document. Error is English text for the localizer; null on success.
        /// </summary>
        Task<ReportSignatureResult> SaveAsync(ReportSignature input, string user);
    }
}
