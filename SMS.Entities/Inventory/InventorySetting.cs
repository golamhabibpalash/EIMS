using System.ComponentModel.DataAnnotations;

namespace SMS.Entities.Inventory
{
    /// <summary>
    /// The school's inventory switches (one row). Each feature can be turned on or off at any time;
    /// a switched-off feature disappears from the menu but its history is kept.
    /// Schema: Resources/sql/Inventory_*.sql (auto-applied by SchemaBootstrapper); permissions: Inventory_Claims_*.sql.
    /// </summary>
    public class InventorySetting : CommonProps
    {
        [Display(Name = "Suppliers & Purchases")]
        public bool EnablePurchases { get; set; } = true;

        [Display(Name = "Issue to Employees")]
        public bool EnableIssues { get; set; } = true;

        [Display(Name = "Damage & Wastage")]
        public bool EnableDamage { get; set; } = true;

        /// <summary>On: a damage entry waits for an approver before stock is deducted. Off: deducted at once.</summary>
        [Display(Name = "Damage needs approval")]
        public bool DamageRequiresApproval { get; set; } = true;

        /// <summary>On: money paid for purchases / to suppliers is posted to Finance › Accounts (once the accounts start date is set).</summary>
        [Display(Name = "Post to Accounts")]
        public bool PostToAccounts { get; set; } = true;

        /// <summary>The account debited when inventory is paid for (normally an expense such as Stationery &amp; Printing).</summary>
        [Display(Name = "Purchases Account")]
        public int? PurchaseAccountId { get; set; }

        /// <summary>The cash / bank account suggested when paying.</summary>
        [Display(Name = "Usually Paid From")]
        public int? DefaultPaidFromAccountId { get; set; }
    }
}
