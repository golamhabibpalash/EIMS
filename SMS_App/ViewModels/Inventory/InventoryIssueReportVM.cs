using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.Entities.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace SMS_App.ViewModels.Inventory;

public class InventoryIssueReportVM
{
    public List<InventoryIssueReportRow> Rows { get; set; } = new();
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? EmployeeId { get; set; }
    public SelectList Employees { get; set; }
}
