using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryCategoryFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the category name."), StringLength(100), Display(Name = "Category Name")]
    public string Name { get; set; }

    [StringLength(300), Display(Name = "Description")]
    public string Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
