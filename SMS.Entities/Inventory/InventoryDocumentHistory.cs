using System;
using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// Who did what to a document and when (recorded, submitted, approved, rejected, cancelled).
    /// </summary>
    public class InventoryDocumentHistory
    {
        public int Id { get; set; }

        public int DocumentId { get; set; }
        public InventoryDocument Document { get; set; }

        [Required, StringLength(40)]
        public string Action { get; set; }

        [StringLength(300)]
        public string Note { get; set; }

        public string By { get; set; }
        public DateTime At { get; set; }
    }
}
