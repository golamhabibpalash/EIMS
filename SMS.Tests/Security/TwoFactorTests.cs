using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SMS.BLL.Managers;
using SMS.BLL.Managers.TwoFactor;
using SMS.BLL.MultiTenancy;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Platform;
using SMS.Entities.Security;
using SMS_App.Utilities.Accounts;
using Xunit;

namespace SMS.Tests.Security
{
    /// <summary>Two-step sign-in: the school's setting, who is asked for a code, and Identity's app codes.</summary>
    public class TwoFactorTests
    {
        private const string Password = "secret1";
        private static readonly string[] KnownRoles = { "SuperAdmin", "Admin", "Teacher", "Student" };

        // ------------------------------------------------------------------ rules

        [Theory]
        [InlineData(TwoFactorMode.Off, true, false)]
        [InlineData(TwoFactorMode.Off, false, false)]
        [InlineData(TwoFactorMode.Optional, true, true)]
        [InlineData(TwoFactorMode.Optional, false, false)]
        [InlineData(TwoFactorMode.Required, true, true)]
        public void A_code_is_asked_only_when_the_school_has_it_on_and_the_user_has_an_app(TwoFactorMode mode, bool hasApp, bool expected)
        {
            Assert.Equal(expected, TwoFactorRules.CodeRequired(new TwoFactorSetting { Mode = mode }, hasApp));
        }

        [Fact]
        public void Required_applies_only_to_the_chosen_roles()
        {
            var setting = new TwoFactorSetting { Mode = TwoFactorMode.Required, RequiredRoles = "SuperAdmin,Admin" };

            Assert.True(TwoFactorRules.MustSetUp(setting, new[] { "admin" }, userHasApp: false));
            Assert.False(TwoFactorRules.MustSetUp(setting, new[] { "Admin" }, userHasApp: true));
            Assert.False(TwoFactorRules.MustSetUp(setting, new[] { "Teacher" }, userHasApp: false));
            Assert.False(TwoFactorRules.CanTurnOff(setting, new[] { "Teacher", "SuperAdmin" }));
            Assert.True(TwoFactorRules.CanTurnOff(setting, new[] { "Teacher" }));

            // Optional (roles kept from before) never forces anyone.
            setting.Mode = TwoFactorMode.Optional;
            Assert.False(TwoFactorRules.MustSetUp(setting, new[] { "Admin" }, userHasApp: false));
            Assert.True(TwoFactorRules.CanTurnOff(setting, new[] { "Admin" }));
        }

        [Fact]
        public void Password_reset_with_the_app_needs_the_setting_and_an_app()
        {
            var on = new TwoFactorSetting { Mode = TwoFactorMode.Optional, AllowPasswordReset = true };
            Assert.True(TwoFactorRules.AppResetAllowed(on, userHasApp: true));
            Assert.False(TwoFactorRules.AppResetAllowed(on, userHasApp: false));
            Assert.False(TwoFactorRules.AppResetAllowed(new TwoFactorSetting { Mode = TwoFactorMode.Optional, AllowPasswordReset = false }, true));
            Assert.False(TwoFactorRules.AppResetAllowed(new TwoFactorSetting { Mode = TwoFactorMode.Off, AllowPasswordReset = true }, true));
        }

        [Fact]
        public void Codes_keys_and_the_qr_link_are_tidied()
        {
            Assert.Equal("123456", TwoFactorRules.NormaliseAppCode(" 123 456 "));
            Assert.Equal("012345", TwoFactorRules.NormaliseAppCode("012-345"));
            Assert.Equal("ABCDE-FGHIJ", TwoFactorRules.NormaliseRecoveryCode(" abcde -fghij "));
            Assert.Equal("abcd efgh ij", TwoFactorRules.FormatKey("ABCDEFGHIJ"));
            Assert.Equal("otpauth://totp/Test%20School%20%26%20College:rahim?secret=KEY&issuer=Test%20School%20%26%20College&digits=6",
                TwoFactorRules.OtpAuthUri("Test School & College", "rahim", "KEY"));
        }

        [Fact]
        public void Identity_two_factor_pages_are_sent_to_the_app_pages()
        {
            Assert.Equal("/TwoFactor", TwoFactorPageGuard.RedirectFor("/Identity/Account/Manage/Disable2fa"));
            Assert.Equal("/TwoFactor", TwoFactorPageGuard.RedirectFor("/identity/account/manage/enableauthenticator/"));
            Assert.Equal("/Accounts/Login", TwoFactorPageGuard.RedirectFor("/Identity/Account/LoginWith2fa"));
            Assert.Null(TwoFactorPageGuard.RedirectFor("/Identity/Account/Manage/ChangePassword"));
            Assert.Null(TwoFactorPageGuard.RedirectFor("/TwoFactor"));
        }

        // ------------------------------------------------------------------ setting

        [Fact]
        public async Task Without_a_saved_setting_it_is_off()
        {
            using var db = NewDb();
            var manager = new TwoFactorSettingManager(new TwoFactorSettingRepository(db));
            Assert.Equal(TwoFactorMode.Off, (await manager.GetSettingAsync()).Mode);
        }

        [Fact]
        public async Task Required_needs_a_role_and_only_existing_roles_are_kept()
        {
            using var db = NewDb();
            var manager = new TwoFactorSettingManager(new TwoFactorSettingRepository(db));

            var none = await manager.SaveAsync(new TwoFactorSetting { Mode = TwoFactorMode.Required, RequiredRoles = "Nobody" }, KnownRoles, "admin");
            Assert.False(none.Ok);
            Assert.Equal("Choose at least one role that must use two-step sign-in.", none.Error);

            var ok = await manager.SaveAsync(new TwoFactorSetting
            {
                Mode = TwoFactorMode.Required, RequiredRoles = "admin, Ghost,superadmin,Admin", AllowRememberDevice = false, AllowPasswordReset = true
            }, KnownRoles, "admin");
            Assert.True(ok.Ok);

            var saved = await manager.GetSettingAsync();
            Assert.Equal(TwoFactorMode.Required, saved.Mode);
            Assert.Equal("Admin,SuperAdmin", saved.RequiredRoles);
            Assert.False(saved.AllowRememberDevice);
            Assert.Equal("admin", saved.EditedBy);

            // Switching to Optional keeps the roles for later.
            Assert.True((await manager.SaveAsync(new TwoFactorSetting { Mode = TwoFactorMode.Optional, RequiredRoles = saved.RequiredRoles }, KnownRoles, "admin")).Ok);
            var optional = await manager.GetSettingAsync();
            Assert.Equal(TwoFactorMode.Optional, optional.Mode);
            Assert.Equal("Admin,SuperAdmin", optional.RequiredRoles);
            Assert.Equal(1, await db.TwoFactorSettings.CountAsync());
        }

        // ------------------------------------------------------------------ sign-in with Identity

        [Theory]
        [InlineData(TwoFactorMode.Off, true, false)]       // off: an app set up earlier is not asked for
        [InlineData(TwoFactorMode.Optional, true, true)]
        [InlineData(TwoFactorMode.Optional, false, false)]
        [InlineData(TwoFactorMode.Required, true, true)]
        public async Task Password_sign_in_asks_for_the_code_as_the_school_setting_says(TwoFactorMode mode, bool hasApp, bool asksForCode)
        {
            using var env = await SignInEnv.CreateAsync(new TwoFactorSetting { Mode = mode, RequiredRoles = "Admin", AllowRememberDevice = true });
            var user = await env.UserAsync("rahim", withApp: hasApp);

            var result = await env.SignIn.PasswordSignInAsync(user.UserName, Password, false, false);

            Assert.Equal(asksForCode, result.RequiresTwoFactor);
            Assert.Equal(!asksForCode, result.Succeeded);
            // The half-signed-in cookie is written only when a code is asked for.
            Assert.Equal(asksForCode, env.Auth.SignedIn.Contains(IdentityConstants.TwoFactorUserIdScheme));
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task A_remembered_device_counts_only_while_the_school_allows_it(bool allowRemember, bool asksForCode)
        {
            using var env = await SignInEnv.CreateAsync(new TwoFactorSetting { Mode = TwoFactorMode.Optional, AllowRememberDevice = allowRemember });
            var user = await env.UserAsync("karim", withApp: true);
            env.Auth.RememberedUserId = user.Id;

            var result = await env.SignIn.PasswordSignInAsync(user.UserName, Password, false, false);

            Assert.Equal(asksForCode, result.RequiresTwoFactor);
        }

        [Fact]
        public async Task The_code_an_authenticator_app_shows_is_accepted()
        {
            using var env = await SignInEnv.CreateAsync(new TwoFactorSetting { Mode = TwoFactorMode.Optional });
            var user = await env.UserAsync("app", withApp: true);
            var key = await env.Users.GetAuthenticatorKeyAsync(user);

            var code = Totp(key, DateTimeOffset.UtcNow);
            Assert.True(await env.Users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code));
            Assert.False(await env.Users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider,
                Totp(key, DateTimeOffset.UtcNow.AddMinutes(-10))));
            // A code with a leading zero survives the int round trip of the reset page ("D6").
            Assert.Equal(6, int.Parse(code).ToString("D6").Length);
            Assert.Equal(code, int.Parse(code).ToString("D6"));
        }

        [Fact]
        public async Task Recovery_codes_work_once_and_typed_in_small_letters()
        {
            using var env = await SignInEnv.CreateAsync(new TwoFactorSetting { Mode = TwoFactorMode.Optional });
            var user = await env.UserAsync("lost", withApp: true);
            var codes = (await env.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, TwoFactorRules.RecoveryCodeCount)).ToList();
            Assert.Equal(TwoFactorRules.RecoveryCodeCount, codes.Count);
            Assert.All(codes, c => Assert.Equal(c, TwoFactorRules.NormaliseRecoveryCode(c)));

            var typed = TwoFactorRules.NormaliseRecoveryCode(" " + codes[0].ToLowerInvariant() + " ");
            Assert.True((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, typed)).Succeeded);
            Assert.False((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, typed)).Succeeded);
            Assert.Equal(TwoFactorRules.RecoveryCodeCount - 1, await env.Users.CountRecoveryCodesAsync(user));
        }

        [Fact]
        public async Task Token_changes_are_saved_across_requests()
        {
            // Each step a new request: the app's context does not track queries (NoTracking), and Identity
            // changes an existing token row in place, so the store must load it tracked.
            using var env = await SignInEnv.CreateAsync(new TwoFactorSetting { Mode = TwoFactorMode.Optional });
            var user = await env.UserAsync("tokens", withApp: true);
            var firstKey = await env.Users.GetAuthenticatorKeyAsync(user);
            var codes = (await env.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10)).ToList();
            env.Db.ChangeTracker.Clear();

            user = await env.Users.FindByNameAsync("tokens");
            Assert.True((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, codes[0])).Succeeded);
            env.Db.ChangeTracker.Clear();
            user = await env.Users.FindByNameAsync("tokens");
            Assert.Equal(9, await env.Users.CountRecoveryCodesAsync(user));
            Assert.False((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, codes[0])).Succeeded);
            env.Db.ChangeTracker.Clear();

            // New codes replace the old ones.
            user = await env.Users.FindByNameAsync("tokens");
            var fresh = (await env.Users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10)).ToList();
            env.Db.ChangeTracker.Clear();
            user = await env.Users.FindByNameAsync("tokens");
            Assert.False((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, codes[1])).Succeeded);
            Assert.True((await env.Users.RedeemTwoFactorRecoveryCodeAsync(user, fresh[0])).Succeeded);
            env.Db.ChangeTracker.Clear();

            // A new key replaces the old one (turning off / admin reset).
            user = await env.Users.FindByNameAsync("tokens");
            await env.Users.ResetAuthenticatorKeyAsync(user);
            env.Db.ChangeTracker.Clear();
            user = await env.Users.FindByNameAsync("tokens");
            Assert.NotEqual(firstKey, await env.Users.GetAuthenticatorKeyAsync(user));
        }

        // ------------------------------------------------------------------ helpers

        private static ApplicationDbContext NewDb() =>
            new(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);

        /// <summary>The TOTP code (RFC 6238: HMAC-SHA1, 30 s, 6 digits) an authenticator app computes from the key.</summary>
        private static string Totp(string base32Key, DateTimeOffset time)
        {
            var key = Base32Decode(base32Key);
            var counter = time.ToUnixTimeSeconds() / 30;
            var bytes = BitConverter.GetBytes(counter);
            if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
            using var hmac = new HMACSHA1(key);
            var hash = hmac.ComputeHash(bytes);
            var offset = hash[^1] & 0x0f;
            var value = ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (value % 1_000_000).ToString("D6");
        }

        private static byte[] Base32Decode(string input)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
            var output = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (var c in input.TrimEnd('=').ToUpperInvariant())
            {
                buffer = (buffer << 5) | alphabet.IndexOf(c);
                bits += 5;
                if (bits >= 8)
                {
                    output.Add((byte)(buffer >> (bits - 8)));
                    bits -= 8;
                }
            }
            return output.ToArray();
        }

        private sealed class SignInEnv : IDisposable
        {
            public ApplicationDbContext Db { get; private init; }
            public UserManager<ApplicationUser> Users { get; private init; }
            public AppSignInManager SignIn { get; private init; }
            public FakeAuth Auth { get; private init; }

            public static async Task<SignInEnv> CreateAsync(TwoFactorSetting setting)
            {
                var db = NewDb();
                db.TwoFactorSettings.Add(setting);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();

                var options = Options.Create(new IdentityOptions());
                var users = new UserManager<ApplicationUser>(new AppUserStore(db), options,
                    new PasswordHasher<ApplicationUser>(), null, null, new UpperInvariantLookupNormalizer(),
                    new IdentityErrorDescriber(), null, NullLogger<UserManager<ApplicationUser>>.Instance);
                users.RegisterTokenProvider(TokenOptions.DefaultAuthenticatorProvider, new AuthenticatorTokenProvider<ApplicationUser>());

                var auth = new FakeAuth();
                var http = new DefaultHttpContext
                {
                    RequestServices = new ServiceCollection().AddSingleton<IAuthenticationService>(auth).BuildServiceProvider()
                };
                var schemes = new AuthenticationOptions();
                foreach (var name in new[] { IdentityConstants.ApplicationScheme, IdentityConstants.TwoFactorUserIdScheme, IdentityConstants.TwoFactorRememberMeScheme })
                    schemes.AddScheme<NoopHandler>(name, name);

                var gate = new AccountAccessGate(
                    new StudentManager(new StudentRepository(db), null, null, null, null),
                    new EmployeeManager(new Repositories.EmployeeRepository(db)),
                    users, new MemoryCache(new MemoryCacheOptions()), new FixedTenant());
                var cache = new TwoFactorSettingsCache(new MemoryCache(new MemoryCacheOptions()), new FixedTenant(),
                    new TwoFactorSettingManager(new TwoFactorSettingRepository(db)), NullLogger<TwoFactorSettingsCache>.Instance);
                var signIn = new AppSignInManager(users, new FixedHttpContext(http),
                    new UserClaimsPrincipalFactory<ApplicationUser>(users, options), options,
                    NullLogger<SignInManager<ApplicationUser>>.Instance,
                    new AuthenticationSchemeProvider(Options.Create(schemes)),
                    new DefaultUserConfirmation<ApplicationUser>(), gate, cache);
                return new SignInEnv { Db = db, Users = users, SignIn = signIn, Auth = auth };
            }

            public async Task<ApplicationUser> UserAsync(string name, bool withApp)
            {
                var user = new ApplicationUser { UserName = name, Email = name + "@school", UserType = 'e', ReferenceId = 0 };
                Assert.True((await Users.CreateAsync(user, Password)).Succeeded);
                if (withApp)
                {
                    await Users.ResetAuthenticatorKeyAsync(user);
                    await Users.SetTwoFactorEnabledAsync(user, true);
                }
                // Like a new request: nothing tracked, the user read fresh.
                Db.ChangeTracker.Clear();
                return await Users.FindByNameAsync(name);
            }

            public void Dispose() => Db.Dispose();
        }

        /// <summary>Records sign-ins; answers the "remembered device" cookie for <see cref="RememberedUserId"/>.</summary>
        private sealed class FakeAuth : IAuthenticationService
        {
            public List<string> SignedIn { get; } = new();
            public string RememberedUserId { get; set; }

            public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string scheme)
            {
                if (scheme == IdentityConstants.TwoFactorRememberMeScheme && RememberedUserId != null)
                {
                    var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, RememberedUserId) }, scheme));
                    return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, scheme)));
                }
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            public Task SignInAsync(HttpContext context, string scheme, ClaimsPrincipal principal, AuthenticationProperties properties)
            {
                SignedIn.Add(scheme);
                return Task.CompletedTask;
            }

            public Task SignOutAsync(HttpContext context, string scheme, AuthenticationProperties properties) => Task.CompletedTask;
            public Task ChallengeAsync(HttpContext context, string scheme, AuthenticationProperties properties) => Task.CompletedTask;
            public Task ForbidAsync(HttpContext context, string scheme, AuthenticationProperties properties) => Task.CompletedTask;
        }

        private sealed class FixedHttpContext : IHttpContextAccessor
        {
            public FixedHttpContext(HttpContext context) => HttpContext = context;
            public HttpContext HttpContext { get; set; }
        }

        private sealed class NoopHandler : IAuthenticationHandler
        {
            public Task InitializeAsync(AuthenticationScheme scheme, HttpContext context) => Task.CompletedTask;
            public Task<AuthenticateResult> AuthenticateAsync() => Task.FromResult(AuthenticateResult.NoResult());
            public Task ChallengeAsync(AuthenticationProperties properties) => Task.CompletedTask;
            public Task ForbidAsync(AuthenticationProperties properties) => Task.CompletedTask;
        }

        private sealed class FixedTenant : ITenantContext
        {
            public TenantInfo Current { get; } = new(1, "test", "Test School", TenantStatus.Active,
                DatabaseProviderKind.PostgreSQL, "", null, "test");
            public bool IsMultiTenant => true;
            public void Set(TenantInfo tenant) { }
        }
    }
}
