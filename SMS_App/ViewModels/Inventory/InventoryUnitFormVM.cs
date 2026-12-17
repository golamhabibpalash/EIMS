using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryUnitFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the unit name."), StringLength(30), Display(Name = "Unit Name")]
    public string Name { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
