using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryItemFormVM
{
    public int Id { get; set; }

    [StringLength(30), Display(Name = "Item Code")]
    public string Code { get; set; }

    [Required(ErrorMessage = "Enter the item name."), StringLength(150), Display(Name = "Item Name")]
    public string Name { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the category."), Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose the unit."), Display(Name = "Unit")]
    public int UnitId { get; set; }

    [Range(0, 999999999, ErrorMessage = "The re-order level cannot be negative."), Display(Name = "Re-order Level")]
    /// <summary>Blank = 0.</summary>
    public decimal? ReorderLevel { get; set; }

    [StringLength(300), Display(Name = "Description")]
    public string Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public SelectList Categories { get; set; }
    public SelectList Units { get; set; }
    /// <summary>Quantity on hand (all stores), shown while editing.</summary>
    public decimal OnHand { get; set; }
}
