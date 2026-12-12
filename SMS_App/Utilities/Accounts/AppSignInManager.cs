using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SMS.Entities;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Accounts;

/// <summary>
/// Identity's sign-in manager plus one rule: a login linked to an inactive student or
/// employee cannot sign in. Identity asks <see cref="CanSignInAsync"/> on every password
/// sign-in, so the web login, the lock-screen unlock and the mobile API login all get it;
/// those report the attempt as <c>IsNotAllowed</c>.
/// </summary>
public class AppSignInManager : SignInManager<ApplicationUser>
{
    private readonly IAccountAccessGate _gate;

    public AppSignInManager(
        UserManager<ApplicationUser> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<ApplicationUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<ApplicationUser> confirmation,
        IAccountAccessGate gate)
        : base(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    {
        _gate = gate;
    }

    public override async Task<bool> CanSignInAsync(ApplicationUser user) =>
        await base.CanSignInAsync(user) && await _gate.IsActiveAsync(user);

    /// <summary>
    /// Identity checks <see cref="CanSignInAsync"/> before the password, so a wrong password for an
    /// inactive account would come back as "not allowed" and tell a stranger the account exists but
    /// is inactive. Only a correct password gets that answer; a wrong one is a plain failure.
    /// </summary>
    public override async Task<SignInResult> CheckPasswordSignInAsync(ApplicationUser user, string password, bool lockoutOnFailure)
    {
        var result = await base.CheckPasswordSignInAsync(user, password, lockoutOnFailure);
        if (result.IsNotAllowed && !await UserManager.CheckPasswordAsync(user, password))
            return SignInResult.Failed;
        return result;
    }
}
