using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Security
{
    /// <summary>
    /// The school's country access rules (one row), edited in Admin › Security Setup › Country Access.
    /// Visitors from the full-access countries use everything; visitors from the abroad countries are
    /// allowed but may make only a few sign-in attempts per address (against password guessing); every
    /// other country is refused, either everywhere or only at sign-in. Off by default.
    /// Schema: Resources/sql/GeoRestriction_*.sql (auto-applied by SchemaBootstrapper); permission: GeoRestriction_Claims_*.sql.
    /// </summary>
    public class GeoRestrictionSetting : CommonProps
    {
        [Display(Name = "Restrict access by country")]
        public bool IsEnabled { get; set; }

        /// <summary>Comma-separated ISO codes with full access, e.g. "BD".</summary>
        [Display(Name = "Full-access countries")]
        [StringLength(1000)]
        public string HomeCountries { get; set; } = "BD";

        /// <summary>Comma-separated ISO codes allowed with tighter sign-in limits (guardians and staff abroad).</summary>
        [Display(Name = "Abroad countries")]
        [StringLength(1000)]
        public string AbroadCountries { get; set; }

        [Display(Name = "Other countries")]
        public GeoOtherCountriesMode OtherCountriesMode { get; set; } = GeoOtherCountriesMode.BlockEverything;

        /// <summary>Sign-in attempts one address in an abroad country may make per 15 minutes.</summary>
        [Display(Name = "Sign-in attempts from abroad")]
        [Range(1, 50)]
        public int AbroadSignInLimit { get; set; } = 5;

        /// <summary>Allow addresses whose country is not known (they are limited like abroad).</summary>
        [Display(Name = "Allow unknown locations")]
        public bool AllowUnknown { get; set; } = true;

        /// <summary>IP addresses or ranges (CIDR) that are always allowed, one per line.</summary>
        [Display(Name = "Always-allowed IP addresses")]
        [StringLength(2000)]
        public string AllowedIps { get; set; }
    }
}
