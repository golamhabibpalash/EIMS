using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using SMS.BLL.Managers.GeoRestriction;
using SMS.BLL.MultiTenancy;
using SMS.Entities.Security;
using System;
using System.Globalization;
using System.Net;
using System.Threading.Tasks;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// The country check (Admin › Security Setup › Country Access). Runs after routing, so it knows
    /// whether the request is a sign-in (<see cref="SignInEndpointAttribute"/>) or exempt
    /// (<see cref="GeoExemptAttribute"/>). /health, /build-info and static files are answered earlier
    /// and never reach it. Refuses requests from countries that are not allowed, and limits how often
    /// one address may try to sign in. <c>GeoRestriction:ForceOff=true</c> in appsettings (or the
    /// environment variable <c>GeoRestriction__ForceOff=true</c>) switches it off for every school,
    /// for when an administrator has locked themselves out.
    /// </summary>
    public class GeoRestrictionMiddleware
    {
        public const string VerdictItem = "GeoRestriction.Verdict";
        private readonly RequestDelegate _next;
        private readonly bool _forceOff;

        public GeoRestrictionMiddleware(RequestDelegate next, IConfiguration config)
        {
            _next = next;
            _forceOff = config.GetValue("GeoRestriction:ForceOff", false);
        }

        public async Task InvokeAsync(HttpContext context, GeoRestrictionSettingsCache settings, GeoIpDatabase database,
            SignInThrottle throttle, GeoBlockLog log, ITenantContext tenant, IStringLocalizer<SharedResource> localizer)
        {
            var endpoint = context.GetEndpoint();
            if (_forceOff || endpoint?.Metadata.GetMetadata<GeoExemptAttribute>() != null)
            {
                await _next(context);
                return;
            }

            var setting = await settings.GetAsync();
            if (setting == null || !setting.IsEnabled)
            {
                await _next(context);
                return;
            }

            var isSignIn = HttpMethods.IsPost(context.Request.Method) && endpoint?.Metadata.GetMetadata<SignInEndpointAttribute>() != null;
            var address = ClientIpResolver.Resolve(context);
            var country = address == null || GeoRestrictionRules.IsPrivate(address) ? null : database.Lookup(address);
            var verdict = GeoRestrictionRules.Decide(setting, address, country, database.IsLoaded, isSignIn);
            context.Items[VerdictItem] = verdict;

            if (verdict.IsBlocked)
            {
                Record(log, tenant, context, address, verdict.Country, "Country");
                var where = verdict.Country == null ? localizer["your location"].Value : GeoCountries.NameOf(verdict.Country);
                await RefuseAsync(context, StatusCodes.Status403Forbidden,
                    Format(localizer["Access from {0} is not allowed. If you need access, please contact the school."].Value, where));
                return;
            }

            if (isSignIn && verdict.SignInLimit > 0)
            {
                var key = tenant.Scoped($"geo-signin:{address}:{verdict.SignInWindowMinutes}");
                if (!throttle.TryAcquire(key, verdict.SignInLimit, verdict.SignInWindowMinutes, out var wait))
                {
                    Record(log, tenant, context, address, verdict.Country, "Too many sign-ins");
                    var minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
                    context.Response.Headers["Retry-After"] = ((int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                    await RefuseAsync(context, StatusCodes.Status429TooManyRequests,
                        Format(localizer["Too many sign-in attempts from your network. Please try again in {0} minutes."].Value, minutes));
                    return;
                }
            }

            await _next(context);
        }

        private static void Record(GeoBlockLog log, ITenantContext tenant, HttpContext context, IPAddress address, string country, string reason) =>
            log.Record(tenant.Scoped("geo"), new GeoBlockLogEntry
            {
                At = DateTime.UtcNow,
                Ip = address?.ToString(),
                Country = country,
                Path = context.Request.Method + " " + context.Request.Path,
                Reason = reason
            });

        private static string Format(string template, object value) => string.Format(CultureInfo.CurrentCulture, template, value);

        /// <summary>JSON for the mobile API and scripts, a small page for browsers.</summary>
        private static async Task RefuseAsync(HttpContext context, int status, string message)
        {
            context.Response.StatusCode = status;
            var request = context.Request;
            var wantsJson = request.Path.StartsWithSegments("/API", StringComparison.OrdinalIgnoreCase)
                || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase)
                || string.Equals(request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
            if (wantsJson)
            {
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsync(JsonConvert.SerializeObject(new { succeeded = false, message }));
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            var text = WebUtility.HtmlEncode(message);
            await context.Response.WriteAsync(
                "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
                "<title>" + status + "</title><style>body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;" +
                "background:#f1f5f9;font-family:system-ui,-apple-system,'Segoe UI',Roboto,'Noto Sans Bengali',sans-serif;color:#0f172a}" +
                ".box{max-width:440px;margin:24px;padding:32px 28px;background:#fff;border-radius:14px;box-shadow:0 10px 30px rgba(15,23,42,.08);text-align:center}" +
                ".ico{width:56px;height:56px;margin:0 auto 16px;border-radius:50%;background:#fee2e2;color:#b91c1c;display:flex;align-items:center;" +
                "justify-content:center;font-size:28px;font-weight:700}p{margin:0;line-height:1.6;font-size:1rem}</style></head>" +
                "<body><div class=\"box\"><div class=\"ico\">!</div><p>" + text + "</p></div></body></html>");
        }
    }
}
