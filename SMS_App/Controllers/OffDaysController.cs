using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SMS_App.Utilities.MACIPServices;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.BLL.Managers.Holidays;
using SMS.Entities.AdditionalModels;
using SMS_App.Utilities.Institutes;
using SMS_App.ViewModels.Holidays;
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

[Authorize]
public class OffDaysController : Controller
{
    private readonly IOffDayManager _offDayManager;
    private readonly IOffDayTypeManager _offDayTypeManager;
    public OffDaysController(IOffDayManager offDayManager, IOffDayTypeManager offDayTypeManager)
    {
        _offDayManager = offDayManager;
        _offDayTypeManager = offDayTypeManager;
    }
    // GET: OffDaysControllercs
    [Authorize(Policy = "IndexOffDaysPolicy")]
    public async Task<ActionResult> Index()
    {
        var objects = await _offDayManager.GetAllAsync();
        return View(objects);
    }

    // GET: OffDaysControllercs/Details/5
    [Authorize(Policy = "DetailsOffDaysPolicy")]
    public async Task<ActionResult> Details(int id)
    {
        OffDay offDay = await _offDayManager.GetByIdAsync(id);
        if (offDay == null)
        {
            return NotFound();
        }
        // The holiday type is not loaded with the holiday; fetch its name for the page.
        ViewBag.OffDayTypeName = (await _offDayTypeManager.GetByIdAsync(offDay.OffDayTypeId))?.OffDayTypeName;
        return View(offDay);
    }

    /// <summary>
    /// Year holiday planner: mark a whole year's holidays at once - weekly off days, the public
    /// holiday list, and any dates picked on a 12-month calendar - then save them together.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = "CreateOffDaysPolicy")]
    public async Task<ActionResult> Year(int? year)
    {
        var y = year is >= 2000 and <= 2100 ? year.Value : InstituteClock.Now().Year;
        var existing = await _offDayManager.GetHolidaysTouchingYearAsync(y);
        var types = (await _offDayTypeManager.GetAllAsync()).OrderBy(t => t.OffDayTypeName).ToList();

        return View(new HolidayYearPlannerVM
        {
            Year = y,
            Types = types.Select(t => new SelectListItem(t.OffDayTypeName, t.Id.ToString(CultureInfo.InvariantCulture))).ToList(),
            Existing = HolidayPlanRules.CoveredDays(existing)
                .Where(d => d.Year == y)
                .Select(d => new HolidayYearPlannerVM.ExistingDay
                {
                    Date = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Name = existing.First(h => h.OffDayStartingDate.Date <= d && d <= (h.OffDayEndDate.Date < h.OffDayStartingDate.Date ? h.OffDayStartingDate.Date : h.OffDayEndDate.Date)).OffDayName
                })
                .OrderBy(d => d.Date)
                .ToList(),
            PublicHolidays = BangladeshPublicHolidays.All.Select(p => new HolidayYearPlannerVM.PublicHoliday
            {
                Name = p.Name,
                NameBangla = p.NameBangla,
                Date = BangladeshPublicHolidays.DateIn(p, y)?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Days = p.Days
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken] // header "RequestVerificationToken"
    [Authorize(Policy = "CreateOffDaysPolicy")]
    public async Task<IActionResult> Year([FromBody] HolidayPlanRequest request,
        [FromServices] Microsoft.Extensions.Localization.IStringLocalizer<SharedResource> l)
    {
        var typeIds = (await _offDayTypeManager.GetAllAsync()).Select(t => t.Id).ToHashSet();
        var result = await _offDayManager.SaveYearPlanAsync(request, typeIds, HttpContext.Session.GetString("UserId"));
        if (!result.Succeeded)
            return BadRequest(new { succeeded = false, message = l[result.Error].Value });
        return Json(new { succeeded = true, result.HolidaysAdded, result.DaysAdded, result.DaysSkipped });
    }

    // GET: OffDaysControllercs/Create
    [Authorize(Policy = "CreateOffDaysPolicy")]
    public async Task<ActionResult> Create()
    {
        ViewBag.OffDayType = new SelectList(await _offDayTypeManager.GetAllAsync(), "Id", "OffDayTypeName");
        return View();
    }

    // POST: OffDaysControllercs/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateOffDaysPolicy")]
    public async Task<ActionResult> Create(OffDay offDay)
    {
        ViewBag.OffDayType = new SelectList(await _offDayTypeManager.GetAllAsync(), "Id", "OffDayTypeName");
        if (ModelState.IsValid)
        {
            try
            {
                OffDay newOffday = new OffDay()
                {
                    OffDayName = offDay.OffDayName,
                    OffDayStartingDate = offDay.OffDayStartingDate,
                    OffDayEndDate = offDay.OffDayEndDate.ToString("yyyy-MM-dd") == "0001-01-01" ? offDay.OffDayStartingDate : offDay.OffDayEndDate,
                    OffDayTypeId = offDay.OffDayTypeId,
                    MACAddress = MACService.GetMAC(),
                    CreatedAt = DateTime.Now,
                    CreatedBy = HttpContext.Session.GetString("UserId"),
                    Description = offDay.Description,
                    TotalDays = 1
                };
                if (offDay.OffDayEndDate.ToString("yyyy-MM-dd") == "0001-01-01")
                {
                    newOffday.TotalDays = 1;
                }
                else
                {
                    newOffday.TotalDays = (offDay.OffDayEndDate.AddDays(1) - offDay.OffDayStartingDate).Days;
                }
                bool isSaved = await _offDayManager.AddAsync(newOffday);
                if (isSaved)
                {
                    ViewData["created"] = "Created Successfully";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch
            {
                return View();
            }
        }

        TempData["failed"] = "Failed";
        return View(offDay);

    }

    // GET: OffDaysControllercs/Edit/5
    [HttpGet]
    [Authorize(Policy = "EditOffDaysPolicy")]
    public async Task<ActionResult> Edit(int id)
    {
        OffDay offDay = await _offDayManager.GetByIdAsync(id);
        if (offDay != null)
        {
            ViewBag.OffDayType = new SelectList(await _offDayTypeManager.GetAllAsync(), "Id", "OffDayTypeName", offDay.OffDayType);
            return View(offDay);
        }
        TempData["failed"] = "Not Found";
        return View();
    }

    // POST: OffDaysControllercs/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "EditOffDaysPolicy")]
    public async Task<ActionResult> Edit(int id, OffDay offDay)
    {
        if (ModelState.IsValid)
        {
            try
            {
                OffDay existingOffDay = await _offDayManager.GetByIdAsync(id);
                existingOffDay.OffDayName = offDay.OffDayName;
                existingOffDay.OffDayTypeId = offDay.OffDayTypeId;
                existingOffDay.OffDayStartingDate = offDay.OffDayStartingDate;
                existingOffDay.OffDayEndDate = offDay.OffDayEndDate;
                int totalDays = (offDay.OffDayEndDate - offDay.OffDayStartingDate).Days;
                existingOffDay.TotalDays = totalDays <= 0 ? 1 : totalDays;                    
                existingOffDay.MACAddress = MACService.GetMAC();
                existingOffDay.EditedAt = DateTime.Now;
                existingOffDay.EditedBy = HttpContext.Session.GetString("UserId");
                existingOffDay.Description = offDay.Description;
                bool isUpdated = await _offDayManager.UpdateAsync(existingOffDay);
                if (isUpdated)
                {
                    TempData["created"] = "Updated Successful";
                    return RedirectToAction(nameof(Index));
                }
            }
            catch
            {
                return View();
            }
        }
        TempData["failed"] = "Not Found";
        return View(offDay);
    }

    // GET: OffDaysControllercs/Delete/5
    [Authorize(Policy = "DeleteOffDaysPolicy")]
    public async Task<ActionResult> Delete(int id)
    {
        OffDay oDay = await _offDayManager.GetByIdAsync(id);
        return View(oDay);
    }

    // POST: OffDaysControllercs/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DeleteOffDaysPolicy")]
    public async Task<ActionResult> Delete(int id, OffDay offDay)
    {
        try
        {
            bool isDeleted = await _offDayManager.RemoveAsync(offDay);
            if (isDeleted)
            {
                TempData["deleted"] = "Off day is deleted";
                return RedirectToAction(nameof(Index));
            }
            else
            {

                TempData["failed"] = "Failed to delete";
                return View(offDay);
            }

        }
        catch
        {
            return View(offDay);
        }
    }
}
