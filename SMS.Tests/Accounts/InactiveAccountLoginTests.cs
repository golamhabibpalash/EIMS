using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SMS.BLL.Managers;
using SMS.BLL.MultiTenancy;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using SMS.Entities.Platform;
using SMS_App.Utilities.Accounts;
using Xunit;

namespace SMS.Tests.Accounts
{
    /// <summary>
    /// A login linked to an inactive student or employee cannot sign in, and a signed-in one
    /// loses access as soon as the status changes; accounts not linked to a person are unaffected.
    /// </summary>
    public class InactiveAccountLoginTests
    {
        private const string Password = "secret1";

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;
        private readonly AccountAccessGate _gate;
        private readonly AppSignInManager _signIn;

        public InactiveAccountLoginTests()
        {
            _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);
            _db.Student.AddRange(
                new Student { Id = 1, Name = "Active student", UniqueId = "1001", ClassRoll = 1, Status = true },
                new Student { Id = 2, Name = "Left school", UniqueId = "1002", ClassRoll = 2, Status = false });
            _db.Employee.AddRange(
                new Employee { Id = 10, EmployeeName = "Teacher", EmployeeNameBangla = "Teacher", Status = true },
                new Employee { Id = 11, EmployeeName = "Resigned", EmployeeNameBangla = "Resigned", Status = false });
            _db.SaveChanges();
            _db.ChangeTracker.Clear();

            var options = Options.Create(new IdentityOptions());
            _users = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(_db), options,
                new PasswordHasher<ApplicationUser>(), null, null, new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(), null, NullLogger<UserManager<ApplicationUser>>.Instance);

            _gate = new AccountAccessGate(
                new StudentManager(new StudentRepository(_db), null, null, null, null),
                new EmployeeManager(new Repositories.EmployeeRepository(_db)),
                _users, new MemoryCache(new MemoryCacheOptions()), new FixedTenant());

            _signIn = new AppSignInManager(_users, new HttpContextAccessor(),
                new UserClaimsPrincipalFactory<ApplicationUser>(_users, options), options,
                NullLogger<SignInManager<ApplicationUser>>.Instance,
                new AuthenticationSchemeProvider(Options.Create(new AuthenticationOptions())),
                new DefaultUserConfirmation<ApplicationUser>(), _gate,
                new TwoFactorSettingsCache(new MemoryCache(new MemoryCacheOptions()), new FixedTenant(),
                    new SMS.BLL.Managers.TwoFactor.TwoFactorSettingManager(new TwoFactorSettingRepository(_db)),
                    NullLogger<TwoFactorSettingsCache>.Instance));
        }

        private async Task<ApplicationUser> UserAsync(string name, char type, int referenceId)
        {
            var user = new ApplicationUser { UserName = name, Email = name + "@school", UserType = type, ReferenceId = referenceId };
            Assert.True((await _users.CreateAsync(user, Password)).Succeeded);
            return await _users.FindByNameAsync(name);
        }

        [Theory]
        [InlineData('s', 1, true)]     // active student
        [InlineData('s', 2, false)]    // inactive student
        [InlineData('e', 10, true)]    // active employee
        [InlineData('e', 11, false)]   // inactive employee
        [InlineData('e', 0, true)]     // admin not linked to an employee
        [InlineData('s', 99, true)]    // linked record missing: not locked out by this rule
        public async Task Password_sign_in_follows_the_linked_person_status(char type, int referenceId, bool allowed)
        {
            var user = await UserAsync($"u{type}{referenceId}", type, referenceId);

            var result = await _signIn.CheckPasswordSignInAsync(user, Password, lockoutOnFailure: false);

            Assert.Equal(allowed, result.Succeeded);
            Assert.Equal(!allowed, result.IsNotAllowed);
        }

        [Fact]
        public async Task A_wrong_password_for_an_inactive_account_does_not_reveal_it_is_inactive()
        {
            var user = await UserAsync("left", 's', 2);

            var result = await _signIn.CheckPasswordSignInAsync(user, "wrong", lockoutOnFailure: false);

            Assert.False(result.IsNotAllowed);     // shown as "Invalid Login Attempt", like any wrong password
            Assert.False(result.Succeeded);
        }

        [Fact]
        public async Task A_signed_in_user_is_cut_off_once_the_status_change_is_forgotten()
        {
            var user = await UserAsync("teacher", 'e', 10);
            Assert.True(await _gate.IsActiveCachedAsync(user.Id));

            var employee = await _db.Employee.AsTracking().SingleAsync(e => e.Id == 10);
            employee.Status = false;
            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();

            // Still the cached answer until the status-change hook drops it...
            Assert.True(await _gate.IsActiveCachedAsync(user.Id));
            await _gate.ForgetAsync('e', 10);
            // ...then the very next request sees the inactive status.
            Assert.False(await _gate.IsActiveCachedAsync(user.Id));
        }

        [Fact]
        public async Task Reactivating_lets_the_same_login_back_in()
        {
            var user = await UserAsync("returning", 's', 2);
            Assert.False((await _signIn.CheckPasswordSignInAsync(user, Password, false)).Succeeded);

            var student = await _db.Student.AsTracking().SingleAsync(s => s.Id == 2);
            student.Status = true;
            await _db.SaveChangesAsync();
            _db.ChangeTracker.Clear();
            await _gate.ForgetAsync('s', 2);

            Assert.True((await _signIn.CheckPasswordSignInAsync(user, Password, false)).Succeeded);
            Assert.True(await _gate.IsActiveCachedAsync(user.Id));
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
