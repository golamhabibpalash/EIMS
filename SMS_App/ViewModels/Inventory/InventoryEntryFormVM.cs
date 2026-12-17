using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>A new inventory entry. Which fields apply depends on <see cref="DocType"/>.</summary>
public class InventoryEntryFormVM
{
    public InventoryDocType DocType { get; set; }

    [Display(Name = "Date")]
    public DateTime DocDate { get; set; }

    [Display(Name = "Store")]
    public int? StoreId { get; set; }

    [Display(Name = "To Store")]
    public int? ToStoreId { get; set; }

    [Display(Name = "Supplier")]
    public int? SupplierId { get; set; }

    [Display(Name = "Issued To")]
    public int? EmployeeId { get; set; }

    [StringLength(100), Display(Name = "Bill / Reference No")]
    public string Reference { get; set; }

    [StringLength(500), Display(Name = "Remarks")]
    public string Remarks { get; set; }

    [Range(0, 999999999, ErrorMessage = "The amount paid cannot be negative."), Display(Name = "Amount Paid")]
    /// <summary>Blank = 0.</summary>
    public decimal? PaidAmount { get; set; }

    [Display(Name = "Paid From")]
    public int? PaidFromAccountId { get; set; }

    public List<InventoryEntryLineVM> Lines { get; set; } = new();

    // ---- For the form (not posted) ----
    public SelectList Stores { get; set; }
    public SelectList Suppliers { get; set; }
    public SelectList Employees { get; set; }
    public SelectList PaidFromAccounts { get; set; }
    public List<InventoryItemOptionVM> Items { get; set; } = new();
    /// <summary>Quantity on hand: store id → item id → quantity.</summary>
    public Dictionary<int, Dictionary<int, decimal>> Available { get; set; } = new();
    /// <summary>Supplier payments: what is owed to each supplier.</summary>
    public Dictionary<int, decimal> SupplierDues { get; set; } = new();
    public bool RequiresApproval { get; set; }
    public bool PostToAccounts { get; set; }
    public DateTime Today { get; set; }
}
