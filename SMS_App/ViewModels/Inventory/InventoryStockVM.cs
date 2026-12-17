using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryStockVM
{
    public List<InventoryStockRow> Rows { get; set; } = new();
    public int? StoreId { get; set; }
    public int? CategoryId { get; set; }
    public bool LowOnly { get; set; }
    public SelectList Stores { get; set; }
    public SelectList Categories { get; set; }
    public int PendingDamage { get; set; }
}
