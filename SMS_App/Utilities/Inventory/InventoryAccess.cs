using Microsoft.AspNetCore.Authorization;
using SMS.Entities.Inventory;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Inventory
{
    /// <summary>
    /// Who may record, see and decide inventory entries, and which entry types a switched-off feature
    /// blocks. Shared by the web screens and the mobile API, so both apply exactly the same rules.
    /// </summary>
    public static class InventoryAccess
    {
        public const string ViewPolicy = "IndexInventoryPolicy";
        public const string SetupPolicy = "SetupInventoryPolicy";
        public const string PurchasePolicy = "PurchaseInventoryPolicy";
        public const string IssuePolicy = "IssueInventoryPolicy";
        public const string DamagePolicy = "DamageInventoryPolicy";
        public const string ApproveDamagePolicy = "ApproveDamageInventoryPolicy";
        public const string CancelPolicy = "CancelInventoryPolicy";

        /// <summary>Every inventory permission; holding any one of them opens the module.</summary>
        public static readonly string[] AllPolicies =
        {
            ViewPolicy, SetupPolicy, PurchasePolicy, IssuePolicy, DamagePolicy, ApproveDamagePolicy, CancelPolicy
        };

        /// <summary>The permission needed to record an entry of this type.</summary>
        public static string CreatePolicy(InventoryDocType type) => type switch
        {
            InventoryDocType.Purchase or InventoryDocType.SupplierPayment => PurchasePolicy,
            InventoryDocType.Issue or InventoryDocType.Transfer => IssuePolicy,
            InventoryDocType.Damage => DamagePolicy,
            _ => SetupPolicy
        };

        /// <summary>False when the entry type belongs to a feature switched off in Inventory › Setup.</summary>
        public static bool IsEnabled(InventoryDocType type, InventorySetting settings) => type switch
        {
            InventoryDocType.Purchase or InventoryDocType.SupplierPayment => settings.EnablePurchases,
            InventoryDocType.Issue => settings.EnableIssues,
            InventoryDocType.Damage => settings.EnableDamage,
            _ => true
        };

        public static async Task<bool> CanAsync(IAuthorizationService auth, ClaimsPrincipal user, string policy) =>
            (await auth.AuthorizeAsync(user, policy)).Succeeded;

        public static Task<bool> CanCreateAsync(IAuthorizationService auth, ClaimsPrincipal user, InventoryDocType type) =>
            CanAsync(auth, user, CreatePolicy(type));

        /// <summary>Anyone who may view inventory, record this kind of entry, or (damage) approve it.</summary>
        public static async Task<bool> CanViewAsync(IAuthorizationService auth, ClaimsPrincipal user, InventoryDocType type) =>
            await CanAsync(auth, user, ViewPolicy)
            || await CanCreateAsync(auth, user, type)
            || (type == InventoryDocType.Damage && await CanAsync(auth, user, ApproveDamagePolicy));
    }
}
