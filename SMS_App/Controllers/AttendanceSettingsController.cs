using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS_App.Utilities.ClassTeachers;
using SMS_App.ViewModels.ClassAttendance;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>
/// Super-admin-only switch (Attendance &gt; Manage &gt; Attendance Settings) for whether Admin /
/// Super Admin may edit and assign class attendance. Off = only the class teacher can change their
/// own class's attendance; everyone else may view. Stored as a single ApplicationSettings row
/// (<see cref="ClassTeacherAccess.AdminAttendanceEditSetting"/>); absent means on.
/// </summary>
[Authorize(Roles = "SuperAdmin")]
public class AttendanceSettingsController : Controller
{
    private readonly IApplicationSettingsManager _settings;

    public AttendanceSettingsController(IApplicationSettingsManager settings) => _settings = settings;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var row = await FindAsync();
        return View(new AttendanceSettingsVM { AdminCanEditAttendance = row?.IsActive ?? true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(AttendanceSettingsVM model)
    {
        var row = await FindAsync();
        var now = DateTime.Now;
        var who = User.Identity?.Name ?? "System";

        if (row == null)
        {
            await _settings.AddAsync(new ApplicationSettings
            {
                SetupName = "Admins can edit/assign class attendance",
                ShortName = ClassTeacherAccess.AdminAttendanceEditSetting,
                IsActive = model.AdminCanEditAttendance,
                Value = model.AdminCanEditAttendance ? "true" : "false",
                Description = "When on, Admin and Super Admin can edit and assign attendance for any class. When off, only the class teacher can.",
                CreatedBy = who, CreatedAt = now, EditedBy = who, EditedAt = now
            });
        }
        else
        {
            row.IsActive = model.AdminCanEditAttendance;
            row.Value = model.AdminCanEditAttendance ? "true" : "false";
            row.EditedBy = who;
            row.EditedAt = now;
            await _settings.UpdateAsync(row);
        }

        TempData["success"] = "Attendance settings saved.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApplicationSettings> FindAsync()
    {
        var all = await _settings.GetAllAsync();
        return all.FirstOrDefault(s =>
            string.Equals(s.ShortName, ClassTeacherAccess.AdminAttendanceEditSetting, StringComparison.OrdinalIgnoreCase));
    }
}
