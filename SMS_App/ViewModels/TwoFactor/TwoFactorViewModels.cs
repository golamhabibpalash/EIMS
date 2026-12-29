using SMS.Entities.Security;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.TwoFactor
{
    /// <summary>The signed-in user's own two-step sign-in page.</summary>
    public class TwoFactorIndexVM
    {
        public TwoFactorMode Mode { get; set; }
        public bool IsEnabled { get; set; }
        public bool IsRequired { get; set; }
        public bool CanTurnOff { get; set; }
        public int RecoveryCodesLeft { get; set; }
        public bool DeviceRemembered { get; set; }
    }

    public class TwoFactorSetupVM
    {
        public string SharedKey { get; set; }
        public string QrDataUri { get; set; }
        public string Issuer { get; set; }
        public string Account { get; set; }
        /// <summary>The otpauth:// link: on a phone, one tap adds the account to the authenticator app.</summary>
        public string OtpAuthUri { get; set; }
        public bool Required { get; set; }

        [Display(Name = "Code from the app")]
        public string Code { get; set; }
    }

    public class TwoFactorCodesVM
    {
        public IReadOnlyList<string> Codes { get; set; } = new List<string>();
        public bool JustEnabled { get; set; }
        /// <summary>Where "I have saved them" goes: the site for a forced setup at sign-in, else the 2FA page.</summary>
        public string ContinueUrl { get; set; }
    }

    /// <summary>The second sign-in step: the code from the app, or a recovery code.</summary>
    public class TwoFactorVerifyVM
    {
        public string Code { get; set; }
        public bool RememberDevice { get; set; }
        public bool UseRecoveryCode { get; set; }
        public string ReturnUrl { get; set; }
        public bool RememberMe { get; set; }
        public bool AllowRememberDevice { get; set; }
    }

    /// <summary>Admin › Security Setup › Two-Step Sign-in.</summary>
    public class TwoFactorSettingsVM
    {
        public TwoFactorSetting Setting { get; set; }
        public List<string> Roles { get; set; } = new();
        public List<string> SelectedRoles { get; set; } = new();
        public List<TwoFactorUserRow> Users { get; set; } = new();
        public string Search { get; set; }
    }

    public class TwoFactorUserRow
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public bool LockedOut { get; set; }
    }
}
