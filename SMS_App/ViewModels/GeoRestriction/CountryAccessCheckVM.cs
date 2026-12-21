using SMS.Entities.Security;

namespace SMS_App.ViewModels.GeoRestriction;

/// <summary>The outcome of the country check for one address: the admin's own connection, or a tested address.</summary>
public class CountryAccessCheckVM
{
    public string Ip { get; set; }
    public string CountryCode { get; set; }
    public string CountryName { get; set; }
    public GeoVerdict PageVerdict { get; set; }
    public GeoVerdict SignInVerdict { get; set; }
}
