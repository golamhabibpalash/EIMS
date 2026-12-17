using Microsoft.AspNetCore.Http;
using SMS.Entities.Inventory;
using SMS_App.MultiTenancy;
using SMS_App.Utilities.OnlineAdmission;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Inventory
{
    /// <summary>
    /// Private storage for inventory attachments (bills, photos of damaged stock, reports) in the
    /// school's private folder ({private}/InventoryFiles/). Nothing here is reachable by URL: files are
    /// streamed only by InventoryEntriesController after it checks the user may see the entry.
    /// </summary>
    public class InventoryFileStore
    {
        public const int MaxFiles = 5;
        public const long MaxBytes = 5 * 1024 * 1024;
        public const string Accept = ".jpg,.jpeg,.png,.pdf";

        // Random 32-hex name + a safe extension; anything else is refused, which also rules out
        // path traversal when a stored name comes back from the database.
        private static readonly Regex StoredNamePattern = new("^[a-f0-9]{32}\\.(jpg|jpeg|png|pdf)$", RegexOptions.Compiled);

        private readonly ITenantFileStorage _storage;

        public InventoryFileStore(ITenantFileStorage storage)
        {
            _storage = storage;
        }

        private string Root => _storage.PrivatePath("InventoryFiles");

        /// <summary>
        /// Checks every upload first (count, size, real file type), then saves them all. On an error
        /// nothing is kept. The error is English text for the localizer, with {0}-style placeholders.
        /// </summary>
        public async Task<(List<InventoryAttachmentInput> Saved, string Error, object[] Args)> SaveAllAsync(IEnumerable<IFormFile> files)
        {
            var uploads = (files ?? Enumerable.Empty<IFormFile>()).Where(f => f != null && f.Length > 0).ToList();
            if (uploads.Count > MaxFiles) return (null, "Attach at most {0} files.", new object[] { MaxFiles });
            foreach (var file in uploads)
            {
                if (file.Length > MaxBytes) return (null, "{0} is larger than {1} MB.", new object[] { file.FileName, MaxBytes / 1024 / 1024 });
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!await AdmissionFileStore.HasExpectedSignatureAsync(file, extension))
                    return (null, "{0} is not a valid photo (JPG, PNG) or PDF file.", new object[] { file.FileName });
            }

            Directory.CreateDirectory(Root);
            var saved = new List<InventoryAttachmentInput>();
            try
            {
                foreach (var file in uploads)
                {
                    var storedName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
                    await using (var stream = new FileStream(Path.Combine(Root, storedName), FileMode.CreateNew))
                    {
                        await file.CopyToAsync(stream);
                    }
                    saved.Add(new InventoryAttachmentInput { StoredName = storedName, FileName = Path.GetFileName(file.FileName), Size = file.Length });
                }
            }
            catch (IOException)
            {
                TryDelete(saved);
                return (null, "The files could not be saved. Try again.", Array.Empty<object>());
            }
            return (saved, null, Array.Empty<object>());
        }

        /// <summary>Opens a stored file for reading, or null when it is missing or the name is not one we issued.</summary>
        public FileStream OpenRead(string storedName)
        {
            if (string.IsNullOrEmpty(storedName) || !StoredNamePattern.IsMatch(storedName)) return null;
            var path = Path.Combine(Root, storedName);
            return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
        }

        /// <summary>Best-effort removal of files whose entry was not saved.</summary>
        public void TryDelete(IEnumerable<InventoryAttachmentInput> files)
        {
            foreach (var file in files ?? Enumerable.Empty<InventoryAttachmentInput>())
            {
                try
                {
                    if (StoredNamePattern.IsMatch(file.StoredName ?? "")) File.Delete(Path.Combine(Root, file.StoredName));
                }
                catch (IOException)
                {
                    // An orphaned file is harmless; failing the user's action over it is not.
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        public static string ContentTypeFor(string storedName) => AdmissionFileStore.ContentTypeFor(storedName);
    }
}
