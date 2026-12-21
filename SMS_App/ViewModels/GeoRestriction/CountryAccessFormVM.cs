using SMS.Entities.Security;

namespace SMS_App.ViewModels.GeoRestriction;

/// <summary>What the Country Access form posts.</summary>
public class CountryAccessFormVM
{
    public bool IsEnabled { get; set; }

    /// <summary>Comma-separated ISO codes (kept in step with the chips by the page script).</summary>
    public string HomeCountries { get; set; }
    public string AbroadCountries { get; set; }

    public GeoOtherCountriesMode OtherCountriesMode { get; set; } = GeoOtherCountriesMode.BlockEverything;
    public int? AbroadSignInLimit { get; set; }
    public bool AllowUnknown { get; set; }
    public string AllowedIps { get; set; }

    public GeoRestrictionSetting ToSetting() => new()
    {
        IsEnabled = IsEnabled,
        HomeCountries = HomeCountries,
        AbroadCountries = AbroadCountries,
        OtherCountriesMode = OtherCountriesMode,
        AbroadSignInLimit = AbroadSignInLimit ?? 0,
        AllowUnknown = AllowUnknown,
        AllowedIps = AllowedIps
    };
}
