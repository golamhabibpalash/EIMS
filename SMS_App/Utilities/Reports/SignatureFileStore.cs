using Microsoft.AspNetCore.Http;
using SMS.BLL.Contracts;
using SMS.Entities.Enums;
using SMS_App.MultiTenancy;
using SMS_App.Utilities.OnlineAdmission;
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Reports
{
    /// <summary>What a document prints in its signature block.</summary>
    public sealed record PrintedSignature(string ImageBase64, string Title, string SignerName);

    /// <summary>
    /// Signature images for Admin › Institute › Signatures, kept in the school's private
    /// {private}/Signatures/ folder (a signature must not be downloadable by URL). Images open
    /// only through ReportSignaturesController.Image, and reports read them here.
    /// </summary>
    public class SignatureFileStore
    {
        public const long MaxBytes = 1024 * 1024;
        public const string Accept = ".png,.jpg,.jpeg";
        public const string DefaultTitle = "Controller of Examinations";

        private static readonly Regex StoredNamePattern = new("^[a-f0-9]{32}\\.(png|jpg|jpeg)$", RegexOptions.Compiled);

        private readonly ITenantFileStorage _storage;
        private readonly IReportSignatureManager _signatures;

        public SignatureFileStore(ITenantFileStorage storage, IReportSignatureManager signatures)
        {
            _storage = storage;
            _signatures = signatures;
        }

        private string Root => _storage.PrivatePath("Signatures");

        public static bool IsStoredName(string name) => !string.IsNullOrEmpty(name) && StoredNamePattern.IsMatch(name);

        /// <summary>Checks the upload (PNG or JPG, real file type, up to 1 MB) and saves it. Error is English text for the localizer.</summary>
        public async Task<(string StoredName, string Error)> SaveAsync(IFormFile file)
        {
            if (file == null || file.Length == 0) return (null, "Upload the signature image.");
            if (file.Length > MaxBytes) return (null, "The signature image must be 1 MB or smaller.");
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".jpeg") || !await AdmissionFileStore.HasExpectedSignatureAsync(file, extension))
                return (null, "The signature must be a PNG or JPG image.");

            Directory.CreateDirectory(Root);
            var storedName = Guid.NewGuid().ToString("N") + extension;
            try
            {
                await using var stream = new FileStream(Path.Combine(Root, storedName), FileMode.CreateNew);
                await file.CopyToAsync(stream);
            }
            catch (IOException)
            {
                return (null, "The image could not be saved. Try again.");
            }
            return (storedName, null);
        }

        public FileStream OpenRead(string storedName)
        {
            if (!IsStoredName(storedName)) return null;
            var path = Path.Combine(Root, storedName);
            return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        }

        public static string ContentType(string storedName) =>
            Path.GetExtension(storedName ?? "").ToLowerInvariant() == ".png" ? "image/png" : "image/jpeg";

        public void TryDelete(string storedName)
        {
            if (!IsStoredName(storedName)) return;
            try { File.Delete(Path.Combine(Root, storedName)); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// The signature block for a document: the active signature from Admin › Institute › Signatures,
        /// otherwise the older Images/Institute/signature.jpg with the usual title, so schools that have
        /// not set one up print exactly what they printed before.
        /// </summary>
        public async Task<PrintedSignature> ForDocumentAsync(SignatureDocument document, string defaultTitle = DefaultTitle)
        {
            try
            {
                var active = await _signatures.GetActiveAsync(document);
                if (active != null)
                {
                    string image = null;
                    if (IsStoredName(active.ImageFile))
                    {
                        var path = Path.Combine(Root, active.ImageFile);
                        if (File.Exists(path)) image = Convert.ToBase64String(await File.ReadAllBytesAsync(path));
                    }
                    return new PrintedSignature(image, active.Title, active.SignerName);
                }
            }
            catch (Exception)
            {
                // A school without the ReportSignatures table yet (schema script not applied) keeps the old signature.
            }

            var legacy = Path.Combine(_storage.WebRootPath, "Images", "Institute", "signature.jpg");
            var legacyImage = File.Exists(legacy) ? Convert.ToBase64String(await File.ReadAllBytesAsync(legacy)) : null;
            return new PrintedSignature(legacyImage, defaultTitle, null);
        }
    }
}
