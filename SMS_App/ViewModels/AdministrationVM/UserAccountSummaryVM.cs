using System;
using System.Collections.Generic;
using System.Linq;

namespace SMS_App.ViewModels.AdministrationVM
{
    /// <summary>
    /// Read-only account overview for the Profile tab of Administrations/UserProfile:
    /// sign-in details, security state, roles and the permissions the user actually has
    /// (granted directly or through a role).
    /// </summary>
    public class UserAccountSummaryVM
    {
        public string UserName { get; set; }
        public string Email { get; set; }
        public bool EmailConfirmed { get; set; }
        public string PhoneNumber { get; set; }
        public bool PhoneNumberConfirmed { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public string AccountType { get; set; }
        public bool LockoutEnabled { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public int AccessFailedCount { get; set; }

        public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;

        public List<string> Roles { get; set; } = new();
        public List<UserPermissionGroupVM> PermissionGroups { get; set; } = new();

        public int PermissionCount => PermissionGroups.Sum(g => g.Permissions.Count);
        public int DirectPermissionCount => PermissionGroups.Sum(g => g.Permissions.Count(p => p.IsDirect));
        public int RolePermissionCount => PermissionGroups.Sum(g => g.Permissions.Count(p => p.Roles.Count > 0));
    }

    /// <summary>One module / sub-module block of effective permissions.</summary>
    public class UserPermissionGroupVM
    {
        public string ModuleName { get; set; }
        public string SubModuleName { get; set; }
        public List<UserPermissionVM> Permissions { get; set; } = new();
    }

    /// <summary>
    /// A permission as the authorization policies see it: by claim type ("View Student Fee
    /// Allocations"), with where it comes from.
    /// </summary>
    public class UserPermissionVM
    {
        public string Name { get; set; }
        public bool IsDirect { get; set; }
        public List<string> Roles { get; set; } = new();
    }
}
