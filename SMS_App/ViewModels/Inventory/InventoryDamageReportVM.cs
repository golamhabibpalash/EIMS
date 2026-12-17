using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryDamageReportVM
{
    public List<InventoryDamageReportRow> Rows { get; set; } = new();
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? StoreId { get; set; }
    public SelectList Stores { get; set; }
}
