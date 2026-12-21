namespace SMS.Entities.Security
{
    /// <summary>Which group a visitor's country falls in.</summary>
    public enum GeoCountrySource
    {
        /// <summary>The check is switched off, or the request is exempt.</summary>
        NotChecked = 0,

        /// <summary>An always-allowed IP address or range, or a private / local address.</summary>
        AllowedIp = 1,

        /// <summary>A full-access country (normally Bangladesh).</summary>
        Home = 2,

        /// <summary>An abroad country: allowed, but sign-in attempts are limited more tightly.</summary>
        Abroad = 3,

        /// <summary>A country in neither list.</summary>
        Other = 4,

        /// <summary>The country of the address is not known (or the country database is not loaded yet).</summary>
        Unknown = 5
    }
}
