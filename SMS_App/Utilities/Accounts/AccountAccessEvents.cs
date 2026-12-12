using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SMS.Entities;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts;

/// <summary>
/// Glue for the cookie and JWT authentication events (Program.cs): is the signed-in user
/// still allowed in? Uses the briefly cached answer from <see cref="IAccountAccessGate"/>.
/// </summary>
public static class AccountAccessEvents
{
    public static Task<bool> IsActiveAsync(HttpContext httpContext, ClaimsPrincipal principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
            return Task.FromResult(true);

        var services = httpContext.RequestServices;
        var userId = services.GetRequiredService<UserManager<ApplicationUser>>().GetUserId(principal);
        return services.GetRequiredService<IAccountAccessGate>().IsActiveCachedAsync(userId);
    }
}
