using SMS.Entities;
using SMS_App.Utilities.Administration;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using Xunit;

namespace SMS.Tests.Accounts
{
    /// <summary>Profile tab of Administrations/UserProfile: effective permissions and their source.</summary>
    public class UserAccountSummaryBuilderTests
    {
        private static readonly List<ProjectModule> Modules = new()
        {
            new ProjectModule
            {
                ModuleName = "Finance",
                SubModuleList = new List<ProjectSubModule>
                {
                    new ProjectSubModule { Id = 38, SubModuleName = "StudentFinance" }
                }
            }
        };

        // The catalogue holds "View Student Fee Allocations" twice (Index… and View… values), as on tum.
        private static readonly List<ClaimStores> Catalogue = new()
        {
            new ClaimStores { ClaimType = "View Student Fee Allocations", ClaimValue = "IndexStudentFeeAllocationsPolicy", SubModuleId = 38 },
            new ClaimStores { ClaimType = "View Student Fee Allocations", ClaimValue = "ViewStudentFeeAllocationsPolicy", SubModuleId = 38 },
            new ClaimStores { ClaimType = "Add Student Fee Allocations Group", ClaimValue = "GroupStudentFeeAllocationsPolicy", SubModuleId = 38 },
        };

        [Fact]
        public void Merges_direct_and_role_grants_by_permission_name()
        {
            var user = new ApplicationUser { UserName = "admin", UserType = 'e' };
            var direct = new[]
            {
                new Claim("View Student Fee Allocations", "IndexStudentFeeAllocationsPolicy"),
                new Claim("View Student Fee Allocations", "ViewStudentFeeAllocationsPolicy"),
            };
            var roles = new Dictionary<string, IList<Claim>>
            {
                ["Teacher"] = new List<Claim>(),
                ["Admin"] = new List<Claim>
                {
                    new Claim("View Student Fee Allocations", "IndexStudentFeeAllocationsPolicy"),
                    new Claim("Add Student Fee Allocations Group", "GroupStudentFeeAllocationsPolicy"),
                    new Claim("Some Legacy Permission", "LegacyPolicy"),
                },
            };

            var summary = UserAccountSummaryBuilder.Build(user, direct, roles, Modules, Catalogue);

            Assert.Equal(new[] { "Admin", "Teacher" }, summary.Roles);
            Assert.Equal("Employee", summary.AccountType);
            Assert.Equal(3, summary.PermissionCount);

            var finance = Assert.Single(summary.PermissionGroups, g => g.ModuleName == "Finance");
            Assert.Equal("StudentFinance", finance.SubModuleName);
            var view = Assert.Single(finance.Permissions, p => p.Name == "View Student Fee Allocations");
            Assert.True(view.IsDirect);
            Assert.Equal(new[] { "Admin" }, view.Roles);
            var group = Assert.Single(finance.Permissions, p => p.Name == "Add Student Fee Allocations Group");
            Assert.False(group.IsDirect);

            // A permission not in the catalogue still shows, filed last under "Other".
            var other = summary.PermissionGroups.Last();
            Assert.Equal(UserAccountSummaryBuilder.OtherGroup, other.ModuleName);
            Assert.Equal("Some Legacy Permission", Assert.Single(other.Permissions).Name);

            Assert.Equal(1, summary.DirectPermissionCount);
            Assert.Equal(3, summary.RolePermissionCount);
        }

        [Fact]
        public void A_user_with_no_grants_has_an_empty_list()
        {
            var summary = UserAccountSummaryBuilder.Build(
                new ApplicationUser { UserName = "new", UserType = 's' },
                new List<Claim>(), new Dictionary<string, IList<Claim>>(), Modules, Catalogue);

            Assert.Empty(summary.Roles);
            Assert.Empty(summary.PermissionGroups);
            Assert.Equal("Student", summary.AccountType);
            Assert.False(summary.IsLockedOut);
        }
    }
}
