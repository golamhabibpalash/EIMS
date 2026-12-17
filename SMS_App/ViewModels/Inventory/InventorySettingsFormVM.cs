using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>The switches on Inventory › Setup.</summary>
public class InventorySettingsFormVM
{
    [Display(Name = "Suppliers & Purchases")]
    public bool EnablePurchases { get; set; }

    [Display(Name = "Issue to Employees")]
    public bool EnableIssues { get; set; }

    [Display(Name = "Damage & Wastage")]
    public bool EnableDamage { get; set; }

    [Display(Name = "Damage needs approval")]
    public bool DamageRequiresApproval { get; set; }

    [Display(Name = "Post to Accounts")]
    public bool PostToAccounts { get; set; }

    [Display(Name = "Purchases Account")]
    public int? PurchaseAccountId { get; set; }

    [Display(Name = "Usually Paid From")]
    public int? DefaultPaidFromAccountId { get; set; }
}
