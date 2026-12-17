using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>A supplier's statement: purchases and payments with the running due.</summary>
public class InventorySupplierDetailsVM
{
    public InventorySupplierRow Row { get; set; }
    public List<InventoryDocumentListItem> Entries { get; set; } = new();
    public bool PurchasesEnabled { get; set; }
}
