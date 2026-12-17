using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryEntryLineVM
{
    public int ItemId { get; set; }
    /// <summary>Blank = 0 (a blank line is ignored when it has no item either).</summary>
    public decimal? Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public InventoryDamageReason? DamageReason { get; set; }

    [StringLength(300)]
    public string Note { get; set; }
}
