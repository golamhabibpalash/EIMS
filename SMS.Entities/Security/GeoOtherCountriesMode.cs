namespace SMS.Entities.Security
{
    /// <summary>What happens to visitors from a country that is in neither list.</summary>
    public enum GeoOtherCountriesMode
    {
        /// <summary>Every page is refused (the default).</summary>
        BlockEverything = 1,

        /// <summary>Pages open, but signing in, registering and password resets are refused.</summary>
        BlockSignInOnly = 2
    }
}
