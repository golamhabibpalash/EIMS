using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>Inventory › Setup: the switches, stores, categories and units on one page.</summary>
public class InventorySetupVM
{
    /// <summary>The open tab: settings, stores, categories or units.</summary>
    public string Tab { get; set; } = "settings";
    public InventorySettingsFormVM Settings { get; set; }
    public List<InventoryStore> Stores { get; set; } = new();
    public List<InventoryCategory> Categories { get; set; } = new();
    public List<InventoryUnit> Units { get; set; } = new();
    /// <summary>Quantity on hand per store.</summary>
    public Dictionary<int, decimal> StoreQuantities { get; set; } = new();
    /// <summary>Number of items per category / unit.</summary>
    public Dictionary<int, int> CategoryItems { get; set; } = new();
    public Dictionary<int, int> UnitItems { get; set; } = new();
    public SelectList PurchaseAccounts { get; set; }
    public SelectList CashAccounts { get; set; }
    /// <summary>Finance › Accounts start date; nothing is posted before it (or at all while it is empty).</summary>
    public DateTime? AccountsStartDate { get; set; }
}
