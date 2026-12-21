using SMS.Entities.Security;
using SMS_App.Utilities.GeoRestriction;
using System;
using System.Collections.Generic;

namespace SMS_App.ViewModels.GeoRestriction;

/// <summary>Admin › Security Setup › Country Access.</summary>
public class CountryAccessVM
{
    public GeoRestrictionSetting Setting { get; set; }

    /// <summary>Code → English name, for the country picker.</summary>
    public IReadOnlyDictionary<string, string> Countries { get; set; }
    public string SuggestedAbroad { get; set; }

    public bool DatabaseLoaded { get; set; }
    public DateTime? DatabaseBuilt { get; set; }
    public DateTime? DatabaseChecked { get; set; }
    public string DatabaseError { get; set; }

    /// <summary>The settings are switched off for every school by GeoRestriction:ForceOff.</summary>
    public bool ForceOff { get; set; }

    public CountryAccessCheckVM You { get; set; }
    public string TestIp { get; set; }
    public CountryAccessCheckVM Test { get; set; }
    public string TestError { get; set; }

    public List<GeoBlockLogEntry> Recent { get; set; } = new();
    public long BlockedTotal { get; set; }

    public int HomeSignInLimit { get; set; }
    public int AbroadWindowMinutes { get; set; }
}
