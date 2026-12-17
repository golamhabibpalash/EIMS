using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventorySupplierIndexVM
{
    public List<InventorySupplierRow> Rows { get; set; } = new();
    public string Search { get; set; }
    public bool ShowInactive { get; set; }
    public bool PurchasesEnabled { get; set; }
}
