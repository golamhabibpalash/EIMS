using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SMS.BLL.Managers.TwoFactor;
using SMS.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts
{
    /// <summary>
    /// When the school requires two-step sign-in for a role, a signed-in user of that role who has not set up
    /// an app is sent to the set-up page before anything else. Web logins only (the mobile API refuses them at
    /// login instead); open pages, the set-up pages themselves and "testing as a user" are left alone.
    /// </summary>
    public class TwoFactorEnrollmentFilter : IAsyncActionFilter
    {
        private readonly TwoFactorSettingsCache _settings;
        private readonly TwoFactorUserStatus _status;
        private readonly UserManager<ApplicationUser> _users;

        public TwoFactorEnrollmentFilter(TwoFactorSettingsCache settings, TwoFactorUserStatus status, UserManager<ApplicationUser> users)
        {
            _settings = settings;
            _status = status;
            _users = users;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (await MustSetUpAsync(context))
            {
                var request = context.HttpContext.Request;
                var ajax = string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
                context.Result = ajax || !HttpMethods.IsGet(request.Method)
                    ? new StatusCodeResult(StatusCodes.Status403Forbidden)
                    : new RedirectToActionResult("Setup", "TwoFactor", new { area = "", required = true });
                return;
            }
            await next();
        }

        private async Task<bool> MustSetUpAsync(ActionExecutingContext context)
        {
            var http = context.HttpContext;
            var principal = http.User;
            if (principal?.Identity?.IsAuthenticated != true
                || principal.Identity.AuthenticationType != IdentityConstants.ApplicationScheme) return false;
            if (context.Controller is Controllers.TwoFactorController) return false;
            if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any()) return false;
            if (IsImpersonating(http)) return false;

            var setting = await _settings.GetAsync();
            var required = TwoFactorRules.ParseRoles(setting.RequiredRoles);
            if (!TwoFactorRules.IsRequiredFor(setting, required.Where(principal.IsInRole))) return false;
            return !await _status.IsEnabledAsync(_users.GetUserId(principal));
        }

        private static bool IsImpersonating(HttpContext http)
        {
            try
            {
                return !string.IsNullOrEmpty(http.Session?.GetString("ImpersonatorId"));
            }
            catch (InvalidOperationException)
            {
                return false; // no session on this request
            }
        }
    }
}
