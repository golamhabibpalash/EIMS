using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

/// <summary>The list of one kind of entry (purchases, issues, …) with its filters.</summary>
public class InventoryEntryIndexVM
{
    public InventoryDocType DocType { get; set; }
    public List<InventoryDocumentListItem> Entries { get; set; } = new();
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public InventoryDocStatus? Status { get; set; }
    public int? StoreId { get; set; }
    public string Search { get; set; }
    public SelectList Stores { get; set; }
    public bool CanCreate { get; set; }
    /// <summary>The feature is switched off in Inventory › Setup: the list stays readable, nothing new can be added.</summary>
    public bool FeatureOff { get; set; }
    /// <summary>Damage entries waiting for a decision (any date).</summary>
    public int PendingCount { get; set; }
    public bool CanApprove { get; set; }
    /// <summary>Transfers need two active stores.</summary>
    public bool NeedsSecondStore { get; set; }
}
