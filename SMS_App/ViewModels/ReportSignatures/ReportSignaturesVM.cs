using SMS.Entities;
using SMS.Entities.Enums;
using System.Collections.Generic;
using System.Linq;

namespace SMS_App.ViewModels.ReportSignatures
{
    /// <summary>Admin › Institute › Signatures.</summary>
    public class ReportSignaturesVM
    {
        public List<ReportSignature> Signatures { get; set; } = new();
        public bool CanManage { get; set; }

        /// <summary>Documents that have no active signature yet (they print the older signature.jpg).</summary>
        public IEnumerable<SignatureDocument> WithoutActive =>
            ReportSignatureLabels.Documents.Where(d => !Signatures.Any(s => s.Document == d && s.IsActive));
    }

    /// <summary>The add / edit form.</summary>
    public class ReportSignatureFormVM
    {
        public int Id { get; set; }
        public SignatureDocument Document { get; set; }
        public string Title { get; set; }
        public string SignerName { get; set; }
        public bool IsActive { get; set; }
    }

    public static class ReportSignatureLabels
    {
        public static readonly SignatureDocument[] Documents = { SignatureDocument.AdmitCard, SignatureDocument.MarkSheet };

        /// <summary>English label (a localizer key).</summary>
        public static string Of(SignatureDocument document) => document switch
        {
            SignatureDocument.AdmitCard => "Admit Card",
            SignatureDocument.MarkSheet => "Mark Sheet",
            _ => document.ToString()
        };

        /// <summary>The title a new signature for the document usually has.</summary>
        public static string DefaultTitle(SignatureDocument document) =>
            document == SignatureDocument.MarkSheet ? "Controller of Examination" : "Controller of Examinations";
    }
}
