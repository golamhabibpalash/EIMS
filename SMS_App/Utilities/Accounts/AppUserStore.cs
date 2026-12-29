using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SMS.DB;
using SMS.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts;

/// <summary>
/// Identity's EF user store, with token rows (authenticator key, recovery codes) loaded tracked.
/// The app's context does not track queries (NoTracking is set globally), and Identity changes an existing
/// token in place (<c>token.Value = ...</c>), so without this a used recovery code, new recovery codes or a new
/// authenticator key were silently never saved.
/// </summary>
public class AppUserStore : UserStore<ApplicationUser, IdentityRole, ApplicationDbContext, string>
{
    public AppUserStore(ApplicationDbContext context, IdentityErrorDescriber describer = null) : base(context, describer)
    {
    }

    protected override Task<IdentityUserToken<string>> FindTokenAsync(ApplicationUser user, string loginProvider, string name, CancellationToken cancellationToken) =>
        Context.Set<IdentityUserToken<string>>().AsTracking()
            .SingleOrDefaultAsync(t => t.UserId == user.Id && t.LoginProvider == loginProvider && t.Name == name, cancellationToken);
}
