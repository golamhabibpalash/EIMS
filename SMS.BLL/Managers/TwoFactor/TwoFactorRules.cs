using SMS.Entities.Security;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SMS.BLL.Managers.TwoFactor
{
    /// <summary>
    /// Pure rules of two-step sign-in: when a code is asked for, who must set it up, and the
    /// small text helpers for the authenticator key and codes.
    /// </summary>
    public static class TwoFactorRules
    {
        public const int RecoveryCodeCount = 10;
        public const int RememberDeviceDays = 30;
        public const int MaxResetCodeAttempts = 5;

        public static bool IsOn(TwoFactorSetting setting) => setting != null && setting.Mode != TwoFactorMode.Off;

        /// <summary>A code is asked for only when the school has it on and the user has set up an app.</summary>
        public static bool CodeRequired(TwoFactorSetting setting, bool userHasApp) => IsOn(setting) && userHasApp;

        /// <summary>True when the school requires it for one of these roles.</summary>
        public static bool IsRequiredFor(TwoFactorSetting setting, IEnumerable<string> roles)
        {
            if (setting?.Mode != TwoFactorMode.Required || roles == null) return false;
            var required = ParseRoles(setting.RequiredRoles);
            return roles.Any(r => required.Contains(r, StringComparer.OrdinalIgnoreCase));
        }

        public static bool MustSetUp(TwoFactorSetting setting, IEnumerable<string> roles, bool userHasApp) =>
            !userHasApp && IsRequiredFor(setting, roles);

        public static bool CanTurnOff(TwoFactorSetting setting, IEnumerable<string> roles) => !IsRequiredFor(setting, roles);

        public static bool AppResetAllowed(TwoFactorSetting setting, bool userHasApp) =>
            IsOn(setting) && setting.AllowPasswordReset && userHasApp;

        public static List<string> ParseRoles(string roles) =>
            (roles ?? string.Empty)
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        public static string JoinRoles(IEnumerable<string> roles)
        {
            var list = (roles ?? Enumerable.Empty<string>())
                .Select(r => r?.Trim()).Where(r => !string.IsNullOrEmpty(r))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(r => r, StringComparer.OrdinalIgnoreCase).ToList();
            return list.Count == 0 ? null : string.Join(",", list);
        }

        /// <summary>The 6-digit app code with spaces / dashes taken out ("123 456" → "123456").</summary>
        public static string NormaliseAppCode(string code) =>
            new string((code ?? string.Empty).Where(char.IsDigit).ToArray());

        /// <summary>A recovery code as typed, without spaces, in capitals (Identity's codes are capitals).</summary>
        public static string NormaliseRecoveryCode(string code) =>
            new string((code ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();

        /// <summary>The key shown under the QR code for typing in by hand: groups of four, lower case.</summary>
        public static string FormatKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < key.Length; i += 4)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(key.AsSpan(i, Math.Min(4, key.Length - i)));
            }
            return sb.ToString().ToLowerInvariant();
        }

        /// <summary>The otpauth:// link the QR code holds (RFC 6238 TOTP, 6 digits, 30 seconds).</summary>
        public static string OtpAuthUri(string issuer, string account, string key)
        {
            issuer = string.IsNullOrWhiteSpace(issuer) ? "SchoolBD" : issuer.Trim().Replace(":", " ");
            account = (account ?? string.Empty).Trim().Replace(":", " ");
            var label = Uri.EscapeDataString(issuer) + ":" + Uri.EscapeDataString(account);
            return $"otpauth://totp/{label}?secret={key}&issuer={Uri.EscapeDataString(issuer)}&digits=6";
        }
    }
}
