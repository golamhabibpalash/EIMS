using System.ComponentModel.DataAnnotations;
using SMS.Entities.Enums;

namespace SMS.Entities
{
    /// <summary>
    /// A signature printed on a document (Admit Card, Mark Sheet), set up in Admin › Institute › Signatures.
    /// The image is kept in the school's private "Signatures" folder, never under wwwroot.
    /// At most one signature per document is active; the active one is printed.
    /// </summary>
    public class ReportSignature : CommonProps
    {
        [Display(Name = "Document")]
        public SignatureDocument Document { get; set; }

        /// <summary>The caption under the signature, e.g. "Controller of Examinations".</summary>
        [Required, StringLength(100), Display(Name = "Title")]
        public string Title { get; set; }

        /// <summary>Optional name of the person signing, printed above the title.</summary>
        [StringLength(100), Display(Name = "Signed By")]
        public string SignerName { get; set; }

        /// <summary>Stored file name in the private Signatures folder.</summary>
        [StringLength(50)]
        public string ImageFile { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }
    }
}
