namespace SMS.Entities.Inventory
{
    /// <summary>
    /// The outcome of an inventory action: Ok with the record's id, or a message for the user
    /// (English text, possibly with {0}-style placeholders filled from <see cref="ErrorArgs"/>; the UI translates it).
    /// </summary>
    public class InventoryResult
    {
        public bool Ok { get; init; }
        public string Error { get; init; }
        /// <summary>Values for the placeholders in <see cref="Error"/> / <see cref="Warning"/>.</summary>
        public object[] ErrorArgs { get; init; } = System.Array.Empty<object>();
        public int Id { get; init; }
        /// <summary>Saved, but something secondary did not happen (e.g. posting to Accounts failed). Shown as a warning.</summary>
        public string Warning { get; init; }

        public static InventoryResult Success(int id = 0, string warning = null) => new() { Ok = true, Id = id, Warning = warning };
        public static InventoryResult Fail(string error, params object[] args) => new() { Ok = false, Error = error, ErrorArgs = args };
    }
}
