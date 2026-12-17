using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>An item as the entry form's line editor needs it (serialised to JSON for the script).</summary>
public class InventoryItemOptionVM
{
    public int Id { get; set; }
    public string Code { get; set; }
    public string Name { get; set; }
    public string Category { get; set; }
    public string Unit { get; set; }
    public decimal AverageCost { get; set; }
    public bool IsActive { get; set; }
}
