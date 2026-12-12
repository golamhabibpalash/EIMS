using SMS.Entities;
using SMS_App.ViewModels.AdministrationVM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;

namespace SMS_App.Utilities.Administration;

/// <summary>
/// Builds the Profile tab of Administrations/UserProfile from data already loaded: the account,
/// its own claims, the claims of each of its roles and the permission catalogue.
/// Permissions are keyed by claim type, because that is what the authorization policies check
/// (e.g. IndexStudentFeeAllocationsPolicy requires the claim type "View Student Fee Allocations").
/// </summary>
public static class UserAccountSummaryBuilder
{
    public const string OtherGroup = "Other";

    public static UserAccountSummaryVM Build(
        ApplicationUser user,
        IEnumerable<Claim> userClaims,
        IReadOnlyDictionary<string, IList<Claim>> roleClaims,
        IEnumerable<ProjectModule> modules,
        IEnumerable<ClaimStores> claimStore)
    {
        var grants = new Dictionary<string, UserPermissionVM>(StringComparer.OrdinalIgnoreCase);
        UserPermissionVM GrantFor(string type)
        {
            if (!grants.TryGetValue(type, out var grant))
                grants[type] = grant = new UserPermissionVM { Name = type };
            return grant;
        }

        foreach (var claim in userClaims ?? Enumerable.Empty<Claim>())
            GrantFor(claim.Type).IsDirect = true;

        var roles = (roleClaims?.Keys ?? Enumerable.Empty<string>()).OrderBy(r => r).ToList();
        foreach (var roleName in roles)
        {
            foreach (var claim in roleClaims[roleName] ?? new List<Claim>())
            {
                var grant = GrantFor(claim.Type);
                if (!grant.Roles.Contains(roleName))
                    grant.Roles.Add(roleName);
            }
        }

        // Claim type -> the module / sub-module it is filed under in the permission catalogue.
        var subModules = (modules ?? Enumerable.Empty<ProjectModule>())
            .SelectMany(m => (m.SubModuleList ?? new List<ProjectSubModule>())
                .Select(sm => (sm.Id, Module: m.ModuleName, SubModule: sm.SubModuleName)))
            .GroupBy(x => x.Id)
            .ToDictionary(g => g.Key, g => g.First());
        var placement = (claimStore ?? Enumerable.Empty<ClaimStores>())
            .Where(c => !string.IsNullOrEmpty(c.ClaimType) && subModules.ContainsKey(c.SubModuleId))
            .GroupBy(c => c.ClaimType, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => subModules[g.First().SubModuleId], StringComparer.OrdinalIgnoreCase);

        var groups = grants.Values
            .GroupBy(p => placement.TryGetValue(p.Name, out var at)
                ? (at.Module, at.SubModule)
                : (Module: OtherGroup, SubModule: OtherGroup))
            .Select(g => new UserPermissionGroupVM
            {
                ModuleName = g.Key.Module,
                SubModuleName = g.Key.SubModule,
                Permissions = g.OrderBy(p => p.Name).ToList()
            })
            .OrderBy(g => g.ModuleName == OtherGroup)
            .ThenBy(g => g.ModuleName)
            .ThenBy(g => g.SubModuleName)
            .ToList();

        return new UserAccountSummaryVM
        {
            UserName = user.UserName,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            TwoFactorEnabled = user.TwoFactorEnabled,
            AccountType = user.UserType switch
            {
                'e' => "Employee",
                's' => "Student",
                _ => OtherGroup
            },
            LockoutEnabled = user.LockoutEnabled,
            LockoutEnd = user.LockoutEnd,
            AccessFailedCount = user.AccessFailedCount,
            Roles = roles,
            PermissionGroups = groups
        };
    }
}
