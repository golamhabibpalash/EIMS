using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts
{
    /// <summary>
    /// Identity's built-in pages for two-step sign-in ignore the school's setting (they would let a user turn it
    /// off where it is required, or turn it on where it is off), so they are sent to the app's own pages.
    /// </summary>
    public static class TwoFactorPageGuard
    {
        private const string Prefix = "/Identity/Account/";

        private static readonly HashSet<string> ManagePages = new(StringComparer.OrdinalIgnoreCase)
        {
            "Manage/TwoFactorAuthentication", "Manage/EnableAuthenticator", "Manage/Disable2fa",
            "Manage/ResetAuthenticator", "Manage/GenerateRecoveryCodes", "Manage/ShowRecoveryCodes"
        };

        private static readonly HashSet<string> LoginPages = new(StringComparer.OrdinalIgnoreCase)
        {
            "LoginWith2fa", "LoginWithRecoveryCode"
        };

        /// <summary>The app path to send this request to, or null when it is not one of those pages.</summary>
        public static string RedirectFor(PathString path)
        {
            var value = path.Value;
            if (value == null || !value.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
            var page = value.Substring(Prefix.Length).TrimEnd('/');
            if (ManagePages.Contains(page)) return "/TwoFactor";
            if (LoginPages.Contains(page)) return "/Accounts/Login";
            return null;
        }

        public static async Task InvokeAsync(HttpContext context, Func<Task> next)
        {
            var target = RedirectFor(context.Request.Path);
            if (target != null)
            {
                context.Response.Redirect(context.Request.PathBase + target);
                return;
            }
            await next();
        }
    }
}
