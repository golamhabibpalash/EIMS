using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Security
{
    /// <summary>Whether the school uses two-step sign-in (an authenticator app code after the password).</summary>
    public enum TwoFactorMode
    {
        /// <summary>Nobody is asked for a code, even someone who set up an app earlier.</summary>
        Off = 0,
        /// <summary>Each user may turn it on for their own login.</summary>
        Optional = 1,
        /// <summary>As optional, and the chosen roles must set it up before they can use the software.</summary>
        Required = 2
    }

    /// <summary>
    /// The school's two-step sign-in rules (one row), edited in Admin › Security Setup › Two-Step Sign-in.
    /// The authenticator key and recovery codes of each user are Identity's own (AspNetUserTokens).
    /// Off by default. Schema: Resources/sql/TwoFactor_*.sql (auto-applied by SchemaBootstrapper).
    /// </summary>
    public class TwoFactorSetting : CommonProps
    {
        [Display(Name = "Two-step sign-in")]
        public TwoFactorMode Mode { get; set; } = TwoFactorMode.Off;

        /// <summary>Comma-separated role names that must use it when <see cref="Mode"/> is Required.</summary>
        [Display(Name = "Required for")]
        [StringLength(1000)]
        public string RequiredRoles { get; set; }

        /// <summary>Lets a user tick "Don't ask again on this device" (30 days).</summary>
        [Display(Name = "Allow \"remember this device\"")]
        public bool AllowRememberDevice { get; set; } = true;

        /// <summary>Lets a user with an app reset a forgotten password with an app code instead of SMS / email.</summary>
        [Display(Name = "Allow password reset with the app")]
        public bool AllowPasswordReset { get; set; } = true;
    }

    public class TwoFactorSettingResult
    {
        public bool Ok { get; private set; }
        public string Error { get; private set; }
        public static TwoFactorSettingResult Success() => new() { Ok = true };
        public static TwoFactorSettingResult Fail(string error) => new() { Ok = false, Error = error };
    }
}
