using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryStoreFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the store name."), StringLength(100), Display(Name = "Store Name")]
    public string Name { get; set; }

    [StringLength(200), Display(Name = "Location")]
    public string Location { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
