using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// A supporting file (bill, photo, report) kept privately and streamed only to permitted users.
    /// </summary>
    public class InventoryAttachment
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public InventoryDocument Document { get; set; }

        /// <summary>Random name on disk (32 hex + extension).</summary>
        [Required, StringLength(50)]
        public string StoredName { get; set; }

        /// <summary>The name the file was uploaded with, for display and download.</summary>
        [Required, StringLength(200)]
        public string FileName { get; set; }

        public long Size { get; set; }

        public string UploadedBy { get; set; }
        public DateTime UploadedAt { get; set; }
    }
}
