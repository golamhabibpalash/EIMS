using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryLedgerVM
{
    public InventoryLedgerReport Report { get; set; }
    public int? ItemId { get; set; }
    public int? StoreId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public SelectList Items { get; set; }
    public SelectList Stores { get; set; }
}
