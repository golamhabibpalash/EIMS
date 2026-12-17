using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryEntryDetailsVM
{
    public InventoryDocument Document { get; set; }
    public string EmployeeName { get; set; }
    public string PaidFromName { get; set; }
    public bool CanApprove { get; set; }
    public bool CanCancel { get; set; }
    public bool CanSeeVouchers { get; set; }
}
