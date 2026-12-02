using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS_App.Utilities.MACIPServices;
using SMS_App.Utilities.Reports;
using SMS_App.Utilities.ShortMessageService;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

[Authorize]
public class AttendanceMachinesController : Controller
{
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly IAttendanceMachineManager _attendanceMachineManager;
    private readonly IEmployeeManager _employeeManager;
    private readonly IStudentManager _studentManager;
    private readonly IDesignationManager _designationManager;
    private readonly IAcademicClassManager _academicClassManager;
    private readonly IAcademicSessionManager _academicSessionManager;
    private readonly IPhoneSMSManager _phoneSMSManager; 
    private readonly IParamBusConfigManager _paramBusConfigManager;
    private readonly IInstituteManager _instituteManager;
    private readonly IAcademicSectionManager _academicSectionManager;
    private readonly IWebHostEnvironment _host;

    private readonly SMS_App.MultiTenancy.ITenantFileStorage _tenantFiles;

    public AttendanceMachinesController(IHttpContextAccessor contextAccessor, IAttendanceMachineManager attendanceMachineManager, IEmployeeManager employeeManager, IStudentManager studentManager, IDesignationManager designationManager, IAcademicClassManager academicClassManager, IAcademicSessionManager academicSessionManager, IPhoneSMSManager phoneSMSManager, IInstituteManager instituteManager, IAcademicSectionManager academicSectionManager, IWebHostEnvironment host, SMS_App.MultiTenancy.ITenantFileStorage tenantFiles, IParamBusConfigManager paramBusConfigManager = null)
    {
        _tenantFiles = tenantFiles;
        _contextAccessor = contextAccessor;
        _attendanceMachineManager = attendanceMachineManager;
        _employeeManager = employeeManager;
        _studentManager = studentManager;
        _designationManager = designationManager;
        _academicClassManager = academicClassManager;
        _academicSessionManager = academicSessionManager;
        _phoneSMSManager = phoneSMSManager;
        _instituteManager = instituteManager;
        _academicSectionManager = academicSectionManager;
        _host = host;
        _paramBusConfigManager = paramBusConfigManager;
    }
    // GET: AttendanceMachinesController
    [Authorize(Policy = "IndexAttendanceMachinesPolicy")]
    public async Task<ActionResult> Index(string attendanceFor, DateTime dateTime, string attendanceType,  int? aSessionId, int? aClassId, int? aSectionId)
    {
        ViewBag.attendanceDate = Convert.ToDateTime(dateTime).ToString("yyyy-MM-dd");
        attendanceType = String.IsNullOrEmpty(attendanceType) ? "all" : attendanceType;

        if (!string.IsNullOrEmpty(attendanceFor) && !string.IsNullOrEmpty(attendanceType))
        {
            ViewBag.attendanceFor = attendanceFor;
            ViewBag.attendanceType = attendanceType;
            ViewBag.aSessionId =aSessionId!=null? aSessionId:null;
            ViewBag.aClassId = aClassId!=null? aClassId:null;
            ViewBag.aSectionId = aSectionId;
        }
        return View(await LoadAttendanceAsync(attendanceFor, dateTime, attendanceType, aSessionId, aClassId, aSectionId));
    }

    /// <summary>
    /// The attendance list exactly as the Index page shows it (same filters, same order), so an
    /// export always matches the screen.
    /// </summary>
    private async Task<List<AttendanceVM>> LoadAttendanceAsync(string attendanceFor, DateTime dateTime, string attendanceType, int? aSessionId, int? aClassId, int? aSectionId)
    {
        attendanceType = String.IsNullOrEmpty(attendanceType) ? "all" : attendanceType;
        var attendanceVMs = new List<AttendanceVM>();
        if (!string.IsNullOrEmpty(attendanceFor))
        {
            var result = await _attendanceMachineManager.GetAttendanceByDateAsync(attendanceFor, dateTime.ToString("yyyy-MM-dd"), attendanceType, aSessionId, aClassId, aSectionId);
            attendanceVMs.AddRange(result);
        }
        // PunchTime is null for absent rows (attendanceType "all"/"absent"); sort those last.
        return attendanceVMs
            .OrderBy(a => a.Class_Designation ?? string.Empty)
            .ThenBy(n => string.IsNullOrEmpty(n.PunchTime) ? "99" : n.PunchTime.Substring(0, 2))
            .ToList();
    }

    // GET: AttendanceMachines/Export?format=pdf|xlsx|docx&... (same filters as Index)
    [Authorize(Policy = "IndexAttendanceMachinesPolicy")]
    public async Task<ActionResult> Export(string format, string attendanceFor, DateTime dateTime, string attendanceType, int? aSessionId, int? aClassId, int? aSectionId)
    {
        format = (format ?? string.Empty).Trim().ToLowerInvariant();
        if (format != "pdf" && format != "xlsx" && format != "docx")
            return BadRequest("Choose an export format: pdf, xlsx or docx.");
        if (attendanceFor != "students" && attendanceFor != "employees")
            return BadRequest("Choose Employee or Student before exporting.");
        if (dateTime == default)
            dateTime = DateTime.Today;
        attendanceType = String.IsNullOrEmpty(attendanceType) ? "all" : attendanceType;

        var rows = await LoadAttendanceAsync(attendanceFor, dateTime, attendanceType, aSessionId, aClassId, aSectionId);
        var sheet = await BuildSheetAsync(rows, attendanceFor, dateTime, attendanceType, aSessionId, aClassId, aSectionId);

        var fileName = $"{(attendanceFor == "students" ? "student" : "employee")}_attendance_{dateTime:yyyy-MM-dd}";
        return format switch
        {
            "xlsx" => File(AttendanceSheetExport.ToXlsx(sheet), AttendanceSheetExport.XlsxContentType, fileName + ".xlsx"),
            "docx" => File(AttendanceSheetExport.ToDocx(sheet), AttendanceSheetExport.DocxContentType, fileName + ".docx"),
            _ => File(AttendanceSheetExport.ToPdf(sheet), "application/pdf", fileName + ".pdf")
        };
    }

    private async Task<AttendanceSheet> BuildSheetAsync(List<AttendanceVM> rows, string attendanceFor, DateTime dateTime, string attendanceType, int? aSessionId, int? aClassId, int? aSectionId)
    {
        var students = attendanceFor == "students";
        var institute = await _instituteManager.GetFirstOrDefaultAsync();

        byte[] logo = null;
        if (!string.IsNullOrEmpty(institute?.Logo))
        {
            var logoPath = Path.Combine(_tenantFiles.WebRootPath, "Images", "Institute", Path.GetFileName(institute.Logo));
            if (System.IO.File.Exists(logoPath))
                logo = await System.IO.File.ReadAllBytesAsync(logoPath);
        }

        var sheet = new AttendanceSheet
        {
            InstituteName = institute?.Name,
            InstituteAddress = institute?.Address,
            Logo = logo,
            Title = students ? "Students Daily Attendance Sheet" : "Employees Daily Attendance Sheet"
        };

        sheet.Filters.Add($"Date: {dateTime:dd MMM yyyy}");
        if (students)
        {
            var session = aSessionId.HasValue ? await _academicSessionManager.GetByIdAsync(aSessionId.Value) : null;
            var academicClass = aClassId.HasValue ? await _academicClassManager.GetByIdAsync(aClassId.Value) : null;
            var section = aSectionId.HasValue ? await _academicSectionManager.GetByIdAsync(aSectionId.Value) : null;
            if (session != null) sheet.Filters.Add($"Session: {session.Name}");
            sheet.Filters.Add($"Class: {academicClass?.Name ?? "All"}");
            if (section != null) sheet.Filters.Add($"Section: {section.Name}");
        }
        sheet.Filters.Add("Showing: " + attendanceType switch { "attended" => "Attended only", "absent" => "Absent only", _ => "All" });

        if (students)
        {
            sheet.Columns.AddRange(new[] { "SL", "Roll", "Student Name", "Class", "Phone", "Guardian Phone", "Punch Time", "Status" });
            sheet.ColumnWidths.AddRange(new[] { 0.6f, 1.2f, 3f, 1.4f, 1.6f, 1.6f, 1.3f, 1.1f });
        }
        else
        {
            sheet.Columns.AddRange(new[] { "SL", "Card", "Employee Name", "Designation", "Phone", "Time", "Status" });
            sheet.ColumnWidths.AddRange(new[] { 0.6f, 1.1f, 3f, 2f, 1.6f, 1.3f, 1.1f });
        }

        var sl = 1;
        foreach (var a in rows)
        {
            var present = !string.IsNullOrWhiteSpace(a.PunchTime);
            if (present) sheet.Present++; else sheet.Absent++;
            var status = present ? "Present" : "Absent";

            sheet.Rows.Add(students
                ? new[] { (sl++).ToString(), a.CardNo, a.Name, a.Class_Designation, PadPhone(a.Phone), PadPhone(a.GuardianPhone), a.PunchTime, status }
                : new[] { (sl++).ToString(), a.CardNo, a.Name, a.Class_Designation, a.Phone, a.PunchTime, status });
        }
        return sheet;
    }

    /// <summary>Student phones are stored without the leading 0; the page shows them padded to 11 digits.</summary>
    private static string PadPhone(string phone) => string.IsNullOrWhiteSpace(phone) ? string.Empty : phone.Trim().PadLeft(11, '0');


    [Authorize(Policy = "DetailsAttendanceMachinesPolicy")]
    public async Task<ActionResult> Details(int id)
    {
        var attendance = await _attendanceMachineManager.GetByIdAsync(id);
        return View(attendance);
    }


    [Authorize(Policy = "CreateAttendanceMachinesPolicy")]
    public async Task<ActionResult> Create()
    {
        ViewData["AcademicClassList"] = new SelectList(await _academicClassManager.GetAllAsync(),"Id","Name");
        // Check-in / check-out windows (Admin > Institute > Config, ParamSL 1-4). A new school has
        // none yet: show the page without the hint instead of failing.
        var configs = await _paramBusConfigManager.GetAllAsync();
        string Param(int sl) => configs.FirstOrDefault(s => s.ParamSL == sl)?.ParamValue;
        ViewBag.checkinStart = Param(1);
        ViewBag.checkinEnd = Param(2);
        ViewBag.checkoutStart = Param(3);
        ViewBag.checkoutEnd = Param(4);
        return View();
    }


    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Policy = "CreateAttendanceMachinesPolicy")]
    public async Task<ActionResult> Create(Tran_MachineRawPunch model, bool isSMSSend)
    {
        string msg = string.Empty;
        ViewData["AcademicClassList"] = new SelectList(await _academicClassManager.GetAllAsync(), "Id", "Name");
        if (ModelState.IsValid)
        {
            try
            {
                string cardNo = model.CardNo;
                //model.CardNo = cardNo.PadLeft(8, '0');
                bool isSaved =await _attendanceMachineManager.AddAsync(model);
                if (isSaved)
                {
                    msg = "New attendance added manually for" + model.CardNo;
                    if (isSMSSend)
                    {
                        Student st = await _studentManager.GetStudentByClassRollAsync(Convert.ToInt32(model.CardNo));
                        if (st != null)
                        {
                            PhoneSMS phoneSMS = new PhoneSMS();
                            phoneSMS.MACAddress = MACService.GetMAC();
                            phoneSMS.CreatedAt = DateTime.Now;
                            phoneSMS.CreatedBy = HttpContext.Session.GetString("UserId");
                            phoneSMS.MobileNumber = st.GuardianPhone == null ? st.PhoneNo : st.GuardianPhone;
                            var smsInstitute = await _instituteManager.GetFirstOrDefaultAsync();
                            phoneSMS.Text = AttendanceSmsText.CheckIn(st.NameBangla, model.PunchDatetime.ToString("hh:mm tt"), AttendanceSmsText.DisplayName(smsInstitute));
                            phoneSMS.SMSType = "CheckIn";
                            bool alreadySent = !SmsSendGate.TryClaim(phoneSMS.MobileNumber, phoneSMS.SMSType)
                                || await _phoneSMSManager.IsSMSSendForAttendance(phoneSMS.MobileNumber, phoneSMS.SMSType, DateTime.Now.ToString("dd-MM-yyyy"));
                            if (!alreadySent)
                            {
                            bool isSend = await MobileSMS.SendSMS(phoneSMS.MobileNumber, phoneSMS.Text);                                
                            if (isSend)
                            {
                                await _phoneSMSManager.AddAsync(phoneSMS);
                                msg = "New attendance added manually with sms for" + model.CardNo;
                            }
                            }
                            else
                            {
                                msg = "Attendance saved; CheckIn SMS already sent to this number today.";
                            }

                        }
                    }
                    TempData["success"] = msg;
                    return View();
                }
            }
            catch (Exception ex)
            {
                TempData["success"] = "Execption: " + ex.Message; 
            }
            
        }
        return View(model);
    }

    // GET: AttendanceMachinesController/Edit/5
    [Authorize(Policy = "EditAttendanceMachinesPolicy")]
    public async Task<ActionResult> Edit(int id)
    {
        var attendance = await _attendanceMachineManager.GetByIdAsync(id);
        return View(attendance);
    }

    // POST: AttendanceMachinesController/Edit/5
    [HttpPost,ValidateAntiForgeryToken]
    [Authorize(Policy = "EditAttendanceMachinesPolicy")]
    public async Task<ActionResult> Edit(int id, Tran_MachineRawPunch model)
    {
        if (id != model.Tran_MachineRawPunchId)
        {
            return NotFound();
        }
        if (ModelState.IsValid)
        {
            await _attendanceMachineManager.UpdateAsync(model);
            return RedirectToAction("Index");
        }

        return View(model);
    }

    // GET: AttendanceMachinesController/Delete/5
    [Authorize(Policy = "DeleteAttendanceMachinesPolicy")]
    public ActionResult Delete(int id)
    {
        return View();
    }

    // POST: AttendanceMachinesController/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DeleteAttendanceMachinesPolicy")]
    public ActionResult Delete(int id, IFormCollection collection)
    {
        try
        {
            return RedirectToAction(nameof(Index));
        }
        catch
        {
            return View();
        }
    }

}
