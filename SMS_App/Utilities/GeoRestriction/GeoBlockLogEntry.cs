using System;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>One refused request, shown on the Country Access page.</summary>
    public class GeoBlockLogEntry
    {
        public DateTime At { get; init; }
        public string Ip { get; init; }
        public string Country { get; init; }
        public string Path { get; init; }

        /// <summary>"Country" (refused by country) or "Too many sign-ins".</summary>
        public string Reason { get; init; }
    }
}
