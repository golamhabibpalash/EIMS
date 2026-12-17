using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventorySupplierFormVM
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the supplier name."), StringLength(150), Display(Name = "Supplier Name")]
    public string Name { get; set; }

    [StringLength(100), Display(Name = "Contact Person")]
    public string ContactPerson { get; set; }

    [StringLength(30), Display(Name = "Phone")]
    public string Phone { get; set; }

    [StringLength(100), EmailAddress(ErrorMessage = "Enter a valid email address."), Display(Name = "Email")]
    public string Email { get; set; }

    [StringLength(300), Display(Name = "Address")]
    public string Address { get; set; }

    [Range(0, 999999999, ErrorMessage = "The opening due cannot be negative."), Display(Name = "Opening Due")]
    /// <summary>Blank = 0.</summary>
    public decimal? OpeningDue { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
