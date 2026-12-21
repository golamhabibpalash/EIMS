namespace SMS.Entities.Security
{
    /// <summary>Outcome of saving the country access settings: an English message template with {n} values when it fails.</summary>
    public class GeoRestrictionResult
    {
        public bool Ok { get; init; }
        public string Error { get; init; }
        public object[] ErrorArgs { get; init; } = System.Array.Empty<object>();

        public static GeoRestrictionResult Success() => new() { Ok = true };
        public static GeoRestrictionResult Fail(string error, params object[] args) => new() { Ok = false, Error = error, ErrorArgs = args };
    }
}
