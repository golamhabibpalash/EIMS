using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Inventory
{
    /// <summary>
    /// Virtual menu claims for Inventory: an item shows only when the user holds its permission AND the
    /// feature is switched on in Inventory › Setup, so a switched-off feature disappears from the menu.
    /// The pages themselves check the permission and the switch again.
    /// </summary>
    public class InventoryMenuClaims
    {
        public const string Purchases = "InventoryPurchasesMenu";
        public const string Issues = "InventoryIssuesMenu";
        public const string Transfers = "InventoryTransfersMenu";
        public const string Damage = "InventoryDamageMenu";
        public const string DamageReport = "InventoryDamageReportMenu";
        public const string IssueReport = "InventoryIssueReportMenu";

        /// <summary>
        /// Stock Adjustments needs the setup permission. It gets its own menu claim so that, in the
        /// permission screens, "Manage Inventory Setup" is filed under Setup and not under Stock.
        /// </summary>
        public const string Adjustments = "InventoryAdjustmentsMenu";

        private static readonly string[] InventoryPolicies =
        {
            "IndexInventoryPolicy", "PurchaseInventoryPolicy", "IssueInventoryPolicy",
            "DamageInventoryPolicy", "ApproveDamageInventoryPolicy", "SetupInventoryPolicy"
        };

        private readonly IInventoryManager _inventory;
        private readonly ILogger<InventoryMenuClaims> _logger;

        public InventoryMenuClaims(IInventoryManager inventory, ILogger<InventoryMenuClaims> logger)
        {
            _inventory = inventory;
            _logger = logger;
        }

        /// <param name="held">The claim values the user holds (policy names).</param>
        public async Task<List<string>> GetAsync(ICollection<string> held)
        {
            var result = new List<string>();
            if (!InventoryPolicies.Any(held.Contains)) return result;
            if (held.Contains("SetupInventoryPolicy")) result.Add(Adjustments);
            try
            {
                var settings = await _inventory.GetSettingsAsync();
                bool Has(string policy) => held.Contains(policy);

                if (settings.EnablePurchases && Has("PurchaseInventoryPolicy")) result.Add(Purchases);
                if (settings.EnableIssues && Has("IssueInventoryPolicy")) result.Add(Issues);
                if (settings.EnableIssues && Has("IndexInventoryPolicy")) result.Add(IssueReport);
                if (settings.EnableDamage && (Has("DamageInventoryPolicy") || Has("ApproveDamageInventoryPolicy"))) result.Add(Damage);
                if (settings.EnableDamage && Has("IndexInventoryPolicy")) result.Add(DamageReport);
                if (Has("IssueInventoryPolicy") && (await _inventory.GetStoresAsync()).Count(s => s.IsActive) > 1) result.Add(Transfers);
            }
            catch (Exception ex)
            {
                // A school whose inventory tables are not there yet still gets its menu.
                _logger.LogWarning(ex, "Reading the inventory settings for the menu failed.");
            }
            return result;
        }
    }
}
