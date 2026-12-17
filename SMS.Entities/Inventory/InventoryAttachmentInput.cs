namespace SMS.Entities.Inventory
{
    /// <summary>
    /// An uploaded file, already checked and stored by the caller.
    /// </summary>
    public class InventoryAttachmentInput
    {
        public string StoredName { get; set; }
        public string FileName { get; set; }
        public long Size { get; set; }
    }
}
