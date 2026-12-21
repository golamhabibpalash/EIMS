namespace SMS.Entities.Security
{
    /// <summary>
    /// The country check's answer for one request: allowed or blocked, why, and (for a sign-in) how
    /// many attempts one address may make in the window.
    /// </summary>
    public class GeoVerdict
    {
        public GeoAccess Access { get; init; } = GeoAccess.Allow;
        public GeoCountrySource Source { get; init; }

        /// <summary>ISO 3166 two-letter code, or null when unknown.</summary>
        public string Country { get; init; }

        /// <summary>Sign-in attempts allowed per address in <see cref="SignInWindowMinutes"/>; 0 = no limit.</summary>
        public int SignInLimit { get; init; }
        public int SignInWindowMinutes { get; init; }

        public bool IsBlocked => Access == GeoAccess.Block;

        public static GeoVerdict NotChecked { get; } = new() { Source = GeoCountrySource.NotChecked };
    }
}
