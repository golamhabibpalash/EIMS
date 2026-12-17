using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryItemIndexVM
{
    public List<InventoryStockRow> Items { get; set; } = new();
    public Dictionary<int, InventoryItem> Details { get; set; } = new();
    public string Search { get; set; }
    public int? CategoryId { get; set; }
    /// <summary>active (default), inactive or all.</summary>
    public string Status { get; set; } = "active";
    public SelectList Categories { get; set; }
    public bool CanManage { get; set; }
}
