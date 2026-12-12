using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SMS.DB;
using SMS.Entities;
using SMS_App.Configurations;
using SMS_App.ViewModels.ModuleSubModuleVM;
using Xunit;

namespace SMS.Tests.MultiTenancy
{
    /// <summary>A new school database must come out of tenant-init with a visible menu for its admin.</summary>
    public class PermissionSeederTests
    {
        private static SiteMap LoadSiteMap()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SMS_App", "SiteMap.Config")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            return SiteMapLoader.Load(Path.Combine(dir.FullName, "SMS_App", "SiteMap.Config"));
        }

        private static ApplicationDbContext NewDb() =>
            new(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        private static UserManager<ApplicationUser> Users(ApplicationDbContext db) =>
            new(new UserStore<ApplicationUser>(db), null, new PasswordHasher<ApplicationUser>(),
                null, null, null, new IdentityErrorDescriber(), null, null);

        [Fact]
        public void PolicyClaims_lists_every_registered_policy()
        {
            var policies = AuthorizationPolicies.PolicyClaims;
            Assert.True(policies.Count >= 250);
            Assert.Contains(("IndexAcademicClassesPolicy", "View Academic Class"), policies);
            Assert.All(policies, p => Assert.False(string.IsNullOrWhiteSpace(p.ClaimType)));
        }

        [Fact]
        public async Task Fresh_database_gets_modules_and_an_admin_who_sees_the_menu()
        {
            using var db = NewDb();
            var users = Users(db);
            var admin = new ApplicationUser { UserName = "admin@brs", Email = "admin@brs", UserType = 'e' };
            Assert.True((await users.CreateAsync(admin)).Succeeded);
            var siteMap = LoadSiteMap();

            var first = await PermissionSeeder.SeedAsync(db, siteMap, users, admin);

            Assert.True(first.Modules > 0);
            Assert.True(first.ClaimStores > 0);
            Assert.Equal(siteMap.Modules.Count(m => !string.IsNullOrWhiteSpace(m.SystemName)),
                await db.ProjectModules.CountAsync(m => m.Status));

            // Same check NavigationViewComponent makes: every menu item with a real policy is visible.
            var policyNames = AuthorizationPolicies.PolicyClaims.Select(p => p.Policy).ToHashSet();
            var claimValues = (await users.GetClaimsAsync(admin)).Select(c => c.Value).ToHashSet();
            var menuPolicies = siteMap.Modules.SelectMany(m => m.Submodules).SelectMany(s => s.Items)
                .Select(i => i.Claim?.Trim()).Where(policyNames.Contains).ToList();
            Assert.NotEmpty(menuPolicies);
            Assert.All(menuPolicies, p => Assert.Contains(p, claimValues));

            var second = await PermissionSeeder.SeedAsync(db, siteMap, users, admin);
            Assert.Equal(new PermissionSeeder.Result(0, 0, 0, 0), second);
        }

        [Fact]
        public async Task Grants_a_just_created_admin_loaded_again_without_tracking()
        {
            // Same shape as PlatformCli.InitTenantDatabaseAsync on a brand-new school: global NoTracking,
            // one context, CreateAsync (tracks the user), then FindByEmailAsync (a second, untracked copy).
            using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking).Options);
            var users = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(db), null,
                new PasswordHasher<ApplicationUser>(), null, null, new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(), null, null);
            Assert.True((await users.CreateAsync(new ApplicationUser { UserName = "admin@tum", Email = "admin@tum", UserType = 'e' })).Succeeded);
            var admin = await users.FindByEmailAsync("admin@tum");

            var result = await PermissionSeeder.SeedAsync(db, LoadSiteMap(), users, admin);

            var expected = AuthorizationPolicies.PolicyClaims.Select(p => (p.ClaimType, p.Policy)).Distinct().Count();
            Assert.Equal(expected, result.AdminClaims);
            Assert.Equal(expected, (await users.GetClaimsAsync(admin)).Count);
        }
        [Fact]
        public async Task Every_policy_is_listed_so_it_can_be_granted_on_the_permission_screen()
        {
            using var db = NewDb();
            var users = Users(db);
            var admin = new ApplicationUser { UserName = "admin@spcs", Email = "admin@spcs", UserType = 'e' };
            Assert.True((await users.CreateAsync(admin)).Succeeded);

            await PermissionSeeder.SeedAsync(db, LoadSiteMap(), users, admin);

            // Without a ClaimStores row, User Profile > Page Permission has no box for the policy, so
            // only the first admin could ever hold it (e.g. the money receipt: ReceiptPaymentReportsPolicy).
            var listed = (await db.ClaimStores.Select(c => c.ClaimValue).ToListAsync()).ToHashSet();
            var unlisted = AuthorizationPolicies.PolicyClaims.Select(p => p.Policy).Distinct()
                .Where(p => !listed.Contains(p)).ToList();
            Assert.Empty(unlisted);

            var receipt = await db.ClaimStores.Include(c => c.SubModule).ThenInclude(s => s.ProjectModule)
                .SingleAsync(c => c.ClaimValue == "ReceiptPaymentReportsPolicy");
            Assert.Equal("View Payment Receipt Report", receipt.ClaimType);
            Assert.Equal(("Finance", "FinanceReports"), (receipt.SubModule.ProjectModule.ModuleName, receipt.SubModule.SubModuleName));

            // Everything has a proper home; the catch-all stays empty today.
            Assert.False(await db.ProjectSubModules.AnyAsync(s => s.SubModuleName == PermissionSeeder.OtherPermissionsSubModule));
        }

        [Fact]
        public async Task Subject_types_get_a_menu_item_and_all_five_assignable_permissions()
        {
            using var db = NewDb();
            var users = Users(db);
            var admin = new ApplicationUser { UserName = "admin@torsa", Email = "admin@torsa", UserType = 'e' };
            Assert.True((await users.CreateAsync(admin)).Succeeded);
            var siteMap = LoadSiteMap();

            await PermissionSeeder.SeedAsync(db, siteMap, users, admin);

            var item = siteMap.Modules.SelectMany(m => m.Submodules).SelectMany(s => s.Items)
                .Single(i => i.Controller == "AcademicSubjectTypes");
            Assert.Equal("Index", item.Action);
            Assert.Equal("IndexAcademicSubjectTypesPolicy", item.Claim);

            // Every Subject Type permission is listed (so it can be given to a role) under Admin > Academic.
            var academic = await db.ProjectSubModules.SingleAsync(s => s.SubModuleName == "AcademicSetup");
            var expected = new[] { "Index", "Details", "Create", "Edit", "Delete" }.Select(a => a + "AcademicSubjectTypesPolicy").ToList();
            var stored = await db.ClaimStores.Where(c => expected.Contains(c.ClaimValue)).ToListAsync();
            Assert.Equal(expected.OrderBy(x => x), stored.Select(c => c.ClaimValue).OrderBy(x => x));
            Assert.All(stored, c => Assert.Equal(academic.Id, c.SubModuleId));
            // Claim types stay exactly as the policies require (including the historical double space).
            Assert.Equal("Create  Subject Type", stored.Single(c => c.ClaimValue == "CreateAcademicSubjectTypesPolicy").ClaimType);

            var granted = (await users.GetClaimsAsync(admin)).Select(c => (c.Type, c.Value)).ToHashSet();
            Assert.All(stored, c => Assert.Contains((c.ClaimType, c.ClaimValue), granted));
        }
    }
}
