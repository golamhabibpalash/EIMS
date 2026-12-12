using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SMS.DB;
using SMS.Entities;
using SMS_App.ViewModels.ModuleSubModuleVM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Configurations;

/// <summary>
/// Gives a freshly created school database what the menu and the permission screens need:
/// ProjectModules / ProjectSubModules / ClaimStores built from SiteMap.Config, and every
/// policy claim granted to the school's admin. Provider-neutral C# counterpart of
/// Resources/sql/Seed_Modules_SubModules_ClaimStores_FromSiteMap.sql +
/// 2026-08-30_SeedClaimStores_and_GrantSuperAdmin.sql (which are SQL Server only).
///
/// Idempotent and additive: existing rows are never updated or removed, so module Status flags
/// a school changed by hand are kept and re-running is safe.
/// </summary>
public static class PermissionSeeder
{
    private const string SeedUser = "SiteMapSeed";

    /// <summary>
    /// Where the permissions of pages with no menu item of their own are listed (matched by the end
    /// of the policy name, longest first). Without a ClaimStores row a permission cannot be ticked on
    /// User Profile > Page Permission, so only the first admin would ever hold it.
    /// </summary>
    private static readonly (string Suffix, string Module, string SubModule)[] NoMenuPagePlacement =
    {
        ("QuestionBanksPolicy", "Academics", "Classroom"),
        ("QuestionFormationPolicy", "Academics", "Classroom"),
        ("ChaptersPolicy", "Administration", "AcademicSetup"),
        ("SubjectEnrollmentPolicy", "Administration", "AcademicSetup"),
        ("EvaluationResultsPolicy", "Administration", "Evaluation"),
        ("EvaluationPeriodsPolicy", "Administration", "Evaluation"),
        ("BloodGroupsPolicy", "Administration", "InstituteSetup"),
        ("DistrictsPolicy", "Administration", "InstituteSetup"),
        ("DivisionsPolicy", "Administration", "InstituteSetup"),
        ("GendersPolicy", "Administration", "InstituteSetup"),
        ("NationalitiesPolicy", "Administration", "InstituteSetup"),
        ("ReligionsPolicy", "Administration", "InstituteSetup"),
        ("UpazilasPolicy", "Administration", "InstituteSetup"),
        ("AccountsPolicy", "Administration", "SecuritySetup"),
        ("RolesPolicy", "Administration", "SecuritySetup"),
        ("ProjectSubModulesPolicy", "ApplicationSetup", "ModuleHierarchy"),
        ("StudentWiseSMSServiceSetupPolicy", "Communication", "Setup"),
        ("AdmitCardReportsPolicy", "Exam_Result", "ExamReports"),
        ("SubjectWiseMarkSheetReportsPolicy", "Exam_Result", "ExamReports"),
        ("ExpensTypesPolicy", "Finance", "Accounts"),
        ("ReceiptPaymentReportsPolicy", "Finance", "FinanceReports"),
        ("StudentPaymentDetailsPolicy", "Finance", "StudentFinance"),
        ("StudentPaymentsPolicy", "Finance", "StudentFinance"),
        ("DesignationTypesPolicy", "HR", "Setup"),
        ("EmpTypesPolicy", "HR", "Setup"),
        ("StudentsReportsPolicy", "StudentManagement", "StudentReports"),
    };

    /// <summary>Catch-all for a new policy nobody has placed yet, so it is still grantable.</summary>
    public const string OtherPermissionsModule = "Administration";
    public const string OtherPermissionsSubModule = "OtherPermissions";

    public sealed record Result(int Modules, int SubModules, int ClaimStores, int AdminClaims)
    {
        public override string ToString() =>
            $"added {Modules} modules, {SubModules} sub-modules, {ClaimStores} permissions, {AdminClaims} admin claims";
    }

    public static async Task<Result> SeedAsync(ApplicationDbContext db, SiteMap siteMap,
        UserManager<ApplicationUser> userManager, ApplicationUser admin)
    {
        var policies = AuthorizationPolicies.PolicyClaims;
        var claimTypeOf = policies
            .GroupBy(p => p.Policy, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ClaimType, StringComparer.OrdinalIgnoreCase);

        var now = DateTime.Now;
        int addedModules = 0, addedSubs = 0, addedClaims = 0;

        var modules = await db.ProjectModules.AsTracking().Include(m => m.SubModuleList).ToListAsync();
        var knownClaimValues = new HashSet<string>(
            await db.ClaimStores.Select(c => c.ClaimValue).ToListAsync(), StringComparer.OrdinalIgnoreCase);

        // Menu items first, remembering which sub-module each "Index..." page belongs to so the
        // page's Create/Edit/Delete policies can be filed under the same sub-module.
        var subModuleByEntity = new List<(string Suffix, ProjectSubModule Sub)>();

        foreach (var module in siteMap.Modules.Where(m => !string.IsNullOrWhiteSpace(m.SystemName)))
        {
            var dbModule = modules.FirstOrDefault(m => m.ModuleName == module.SystemName);
            if (dbModule == null)
            {
                dbModule = new ProjectModule
                {
                    ModuleName = module.SystemName,
                    Status = true,
                    Remarks = module.DisplayName,
                    SubModuleList = new List<ProjectSubModule>(),
                    CreatedBy = SeedUser, CreatedAt = now, EditedBy = SeedUser, EditedAt = now
                };
                db.ProjectModules.Add(dbModule);
                modules.Add(dbModule);
                addedModules++;
            }
            dbModule.SubModuleList ??= new List<ProjectSubModule>();

            foreach (var sub in module.Submodules.Where(s => !string.IsNullOrWhiteSpace(s.SystemName)))
            {
                var dbSub = dbModule.SubModuleList.FirstOrDefault(s => s.SubModuleName == sub.SystemName);
                if (dbSub == null)
                {
                    dbSub = new ProjectSubModule
                    {
                        SubModuleName = sub.SystemName,
                        ProjectModule = dbModule,
                        Status = true,
                        Remarks = sub.DisplayName,
                        ClaimStoresList = new List<ClaimStores>(),
                        CreatedBy = SeedUser, CreatedAt = now, EditedBy = SeedUser, EditedAt = now
                    };
                    dbModule.SubModuleList.Add(dbSub);
                    addedSubs++;
                }

                foreach (var policy in sub.Items.Select(i => i.Claim?.Trim()).Where(c => !string.IsNullOrEmpty(c)))
                {
                    var suffix = EntitySuffix(policy);
                    if (suffix != null)
                        subModuleByEntity.Add((suffix, dbSub));

                    if (claimTypeOf.TryGetValue(policy, out var claimType) && knownClaimValues.Add(policy))
                    {
                        db.ClaimStores.Add(NewClaim(claimType, policy, dbSub, now));
                        addedClaims++;
                    }
                }
            }
        }

        ProjectSubModule SubModule(string moduleName, string subName)
        {
            var dbModule = modules.FirstOrDefault(m => m.ModuleName == moduleName);
            if (dbModule == null)
            {
                dbModule = new ProjectModule
                {
                    ModuleName = moduleName,
                    Status = true,
                    Remarks = moduleName,
                    SubModuleList = new List<ProjectSubModule>(),
                    CreatedBy = SeedUser, CreatedAt = now, EditedBy = SeedUser, EditedAt = now
                };
                db.ProjectModules.Add(dbModule);
                modules.Add(dbModule);
                addedModules++;
            }
            dbModule.SubModuleList ??= new List<ProjectSubModule>();
            var dbSub = dbModule.SubModuleList.FirstOrDefault(s => s.SubModuleName == subName);
            if (dbSub == null)
            {
                dbSub = new ProjectSubModule
                {
                    SubModuleName = subName,
                    ProjectModule = dbModule,
                    Status = true,
                    Remarks = subName,
                    ClaimStoresList = new List<ClaimStores>(),
                    CreatedBy = SeedUser, CreatedAt = now, EditedBy = SeedUser, EditedAt = now
                };
                dbModule.SubModuleList.Add(dbSub);
                addedSubs++;
            }
            return dbSub;
        }

        // Every other policy gets a ClaimStores row too, or nobody but the first admin could ever be
        // given it. Page actions (Create/Edit/Delete/Details...) go under the sub-module of the longest
        // matching Index page; pages with no menu item under NoMenuPagePlacement; anything still
        // unplaced under Administration > OtherPermissions.
        foreach (var (policy, claimType) in policies)
        {
            if (knownClaimValues.Contains(policy))
                continue;
            var owner = subModuleByEntity
                .Where(e => policy.EndsWith(e.Suffix, StringComparison.Ordinal))
                .OrderByDescending(e => e.Suffix.Length)
                .Select(e => e.Sub)
                .FirstOrDefault();
            if (owner == null)
            {
                var placed = NoMenuPagePlacement
                    .Where(p => policy.EndsWith(p.Suffix, StringComparison.Ordinal))
                    .OrderByDescending(p => p.Suffix.Length)
                    .Select(p => (p.Module, p.SubModule))
                    .FirstOrDefault();
                owner = placed.Module != null
                    ? SubModule(placed.Module, placed.SubModule)
                    : SubModule(OtherPermissionsModule, OtherPermissionsSubModule);
            }
            if (knownClaimValues.Add(policy))
            {
                db.ClaimStores.Add(NewClaim(claimType, policy, owner, now));
                addedClaims++;
            }
        }

        await db.SaveChangesAsync();

        // A freshly created admin (DbSeeder in the same scope) is still tracked, while `admin` may be a
        // second, untracked copy loaded by FindByEmailAsync (NoTracking is global). AddClaimsAsync
        // attaches it, which throws on the duplicate key, so start the claims step with a clean tracker.
        db.ChangeTracker.Clear();

        // Grant the admin every policy. A claim's Type satisfies the policy; its Value (the policy
        // name) is what NavigationViewComponent matches menu items against.
        var existing = (await userManager.GetClaimsAsync(admin))
            .Select(c => (c.Type, c.Value))
            .ToHashSet();
        var grant = policies
            .Select(p => (p.ClaimType, p.Policy))
            .Distinct()
            .Where(p => !existing.Contains(p))
            .Select(p => new Claim(p.ClaimType, p.Policy))
            .ToList();
        if (grant.Count > 0)
        {
            var result = await userManager.AddClaimsAsync(admin, grant);
            if (!result.Succeeded)
                throw new InvalidOperationException("Granting admin claims failed: " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        return new Result(addedModules, addedSubs, addedClaims, grant.Count);
    }

    /// <summary>"IndexAcademicClassesPolicy" → "AcademicClassesPolicy"; null for non-index pages.</summary>
    private static string EntitySuffix(string policy)
    {
        foreach (var prefix in new[] { "Index", "View" })
        {
            if (policy.StartsWith(prefix, StringComparison.Ordinal) && policy.Length > prefix.Length + "Policy".Length)
                return policy[prefix.Length..];
        }
        return null;
    }

    private static ClaimStores NewClaim(string claimType, string policy, ProjectSubModule sub, DateTime now) => new()
    {
        ClaimType = claimType,
        ClaimValue = policy,
        SubModule = sub,
        CreatedBy = SeedUser, CreatedAt = now, EditedBy = SeedUser, EditedAt = now
    };
}
