using Hangfire;
using Hangfire.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using SMS_App.Utilities.EmailServices;
using SMS_App.Utilities.EmailServices.EmailVM;
using SMS_App.Utilities.MACIPServices;
using SMS_App.Utilities.ShortMessageService;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS.Entities.Utilities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
[Authorize]
public class HangfireController : ControllerBase
{
    private readonly IStudentManager _studentManager;
    private readonly IAttendanceMachineManager _attendanceMachineManager;
    private readonly IAttendanceMachineService _attendanceMachineService;
    private readonly IEmployeeManager _employeeManager;
    private readonly IPhoneSMSManager _phoneSMSManager;
    private readonly ISetupMobileSMSManager _setupMobileSMSManager;
    private readonly IOffDayManager _offDayManager;
    private readonly IInstituteManager _instituteManager;
    private readonly IStudentPaymentManager _studentPaymentManager;
    private readonly IParamBusConfigManager _paramBusConfigManager;
    private readonly IWebHostEnvironment _webHostEnvironment;

    #region Constructor Start =================================================
    public HangfireController(IStudentManager studentManager, IAttendanceMachineManager attendanceMachineManager, IAttendanceMachineService attendanceMachineService, IEmployeeManager employeeManager, IPhoneSMSManager phoneSMSManager, ISetupMobileSMSManager setupMobileSMSManager, IOffDayManager offDayManager, IInstituteManager instituteManager, IStudentPaymentManager studentPaymentManager, IParamBusConfigManager paramBusConfigManager, IWebHostEnvironment webHostEnvironment)
    {
        _studentManager = studentManager;
        _attendanceMachineManager = attendanceMachineManager;
        _attendanceMachineService = attendanceMachineService;
        _employeeManager = employeeManager;
        _phoneSMSManager = phoneSMSManager;
        _setupMobileSMSManager = setupMobileSMSManager;
        _offDayManager = offDayManager;
        _instituteManager = instituteManager;
        _studentPaymentManager = studentPaymentManager;
        _paramBusConfigManager = paramBusConfigManager;
        _webHostEnvironment = webHostEnvironment;
    }
    #endregion Constructor Finished xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxX


    [HttpGet]
    public async Task<IActionResult> AttendanceBackgroundJob()
    {
        if (JobStorage.Current == null)
        {
            return Content("Hangfire is not enabled on this server (Hangfire:IsEnabled=false). Enable it and restart before registering schedules.");
        }
        Institute institute = await _instituteManager.GetFirstOrDefaultAsync();
        if (institute == null)
        {
            return Content("Institute information not found. Complete the institute profile first.");
        }
        try
        {
        var jobs = JobStorage.Current.GetConnection().GetRecurringJobs();
        DateTime instituteStartTime = institute.StartingTime;
        DateTime instituteCloseTime = institute.ClosingTime;
        DateTime instituteLateTime = institute.LateTime;

        var startTimeHr = instituteStartTime.Hour;
        var startTimeMn = instituteStartTime.Minute;

        var instituteEndHr = instituteCloseTime.Hour;
        var instituteEndMn = instituteCloseTime.Minute;

        var lateTimeHr = instituteLateTime.Hour;
        var lateTimeMn = instituteLateTime.Minute;

        foreach (var item in jobs)
        {
            BackgroundJob.Delete(item.Id);
            RecurringJob.RemoveIfExists(item.Id);
        }

        SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
        if (setupMobileSMS != null)
        {
            if (setupMobileSMS.CheckInSMSSummary == true)
            {
                string recurringJobId = "SendCheckinSummarySMS";
                RecurringJobOptions options = new()
                {
                    TimeZone = TimeZoneInfo.Local,
                };
                var smsTime = await _paramBusConfigManager.GetByParamSL(7);
                // ParamValue must be 24-hour "HH:mm". Anything else (empty, "11:05 AM",
                // "08:00:00") falls back to one hour after opening so a bad row can
                // never produce an invalid CRON and kill the whole registration.
                var (finalTimeHr, finalTimeMn) = ParseClockTime(smsTime?.ParamValue, startTimeHr + 1, startTimeMn + 5);

                var cronEx = $"{finalTimeMn} {finalTimeHr} * * 0-4,6";
                RecurringJob.AddOrUpdate(recurringJobId, () => SMSSendDailyAttendanceSummary(), cronEx, options);
                //At 11:05 AM, Saturday through Thursday
            }
            if (setupMobileSMS.CheckInSMSService == true)
            {
                string recurringJobId = "SendCheckinSMS";
                RecurringJobOptions options = new()
                {
                    TimeZone = TimeZoneInfo.Local,
                };
                var smsStartTime = await _paramBusConfigManager.GetByParamSL(1);
                var smsEndStop = await _paramBusConfigManager.GetByParamSL(2);
                var window = ParseHourWindow(smsStartTime?.ParamValue, smsEndStop?.ParamValue, startTimeHr - 1, startTimeHr + 1);

                var cronEx = $"*/10 {window.FromHr}-{window.ToHr} * * 0-4,6";
                RecurringJob.AddOrUpdate(recurringJobId, () => SendCheckInSMS(), cronEx, options);
                //Every 10 minutes, between 08:00 AM and 09:59 AM, Saturday through Thursday
            }
            if (setupMobileSMS.CheckOutSMSService == true)
            {
                string recurringJobId = "SendCheckoutSMS";
                RecurringJobOptions options = new()
                {
                    TimeZone = TimeZoneInfo.Local,
                };
                var checkOutStartTime = await _paramBusConfigManager.GetByParamSL(3);
                var checkOutEndTime = await _paramBusConfigManager.GetByParamSL(4);

                int smsStartTime = (startTimeHr + instituteEndHr) / 2;
                int smsEndTime = instituteEndHr + 1;
                var window = ParseHourWindow(checkOutStartTime?.ParamValue, checkOutEndTime?.ParamValue, smsStartTime, smsEndTime);
                var cron = $"*/10 {window.FromHr}-{window.ToHr} * * 0-4,6";
                RecurringJob.AddOrUpdate(recurringJobId, () => SendCheckOutSMS(), cron, options);
                //Every 10 minutes, between 12:00 PM and 03:59 PM, Saturday through Thursday
            }
            if (setupMobileSMS.AbsentNotification == true)
            {
                string recurringJobId = "AbsentNotificationSMS";
                RecurringJobOptions options = new()
                {
                    TimeZone = TimeZoneInfo.Local,
                };
                var absentStudentNotifiactionTime = await _paramBusConfigManager.GetByParamSL(8);
                int smsTimeHr = startTimeHr + 2;
                var (notificationTimeHr, notificationTimeMn) = ParseClockTime(absentStudentNotifiactionTime?.ParamValue, smsTimeHr, 1);
                var cron = $"{notificationTimeMn} {notificationTimeHr} * * 0-4,6";
                RecurringJob.AddOrUpdate(recurringJobId, () => SendAbsentNotificationSMS(), cron, options);
                //At 10:00:01 AM, Saturday through Thursday
            }
            if (setupMobileSMS.DailyCollectionSMSService == true)
            {
                string recurringJobId = "DailyCollectionSummerySMS";
                RecurringJobOptions options = new()
                {
                    TimeZone = TimeZoneInfo.Local
                };
                var dailyCollectionSummmeryNotificationTime = await _paramBusConfigManager.GetByParamSL(9);
                var (notificationTimeHr, notifucationTimeMn) = ParseClockTime(dailyCollectionSummmeryNotificationTime?.ParamValue, 18, 1);

                var cron = $"{notifucationTimeMn} {notificationTimeHr} * * 0-4,6";
                RecurringJob.AddOrUpdate(recurringJobId, () => SendDailyCollectionSMS(), cron, options);
                //At 6:00 pm, saturday through Thursday
                //0 18 ? *SUN,MON,TUE,WED,THU,SAT *
            }
        }

        // Fingerprint Machine Jobs Start ==========================================
        var machineOptions = new RecurringJobOptions
        {
            TimeZone = TimeZoneInfo.Local,
        };

        //Pull attendance from all active machines: every 10 minutes, Saturday through Thursday, 6 AM - 5 PM
        RecurringJob.AddOrUpdate("MachineAttendancePull", () => PullAllMachinesAttendance(), "*/10 6-17 * * 0-4,6", machineOptions);

        //Health check all machines: every 15 minutes
        RecurringJob.AddOrUpdate("MachineHealthCheck", () => CheckAllMachinesHealth(), "*/15 * * * *", machineOptions);

        //Sync users to all machines: daily at 2 AM
        RecurringJob.AddOrUpdate("MachineUserSync", () => SyncAllMachinesUsers(), "0 2 * * *", machineOptions);
        // Fingerprint Machine Jobs Finished xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx

        return RedirectToAction("SMSControl", "Setup");
        }
        catch (Exception ex)
        {
            return Content("Could not register schedules: " + ex.Message);
        }
    }

    /// <summary>
    /// Parses a ParamBusConfig "HH:mm" value defensively. Anything unparseable
    /// (null, empty, "11:05 AM", "08:00:00") falls back to the supplied default,
    /// so a bad config row can never build an invalid CRON expression and take
    /// down the whole schedule registration with a 500.
    /// </summary>
    private static (string Hr, string Mn) ParseClockTime(string paramValue, int fallbackHr, int fallbackMn)
    {
        if (!string.IsNullOrWhiteSpace(paramValue))
        {
            var parts = paramValue.Trim().Split(':');
            if (parts.Length >= 2)
            {
                string digitsHr = new string(parts[0].Where(char.IsDigit).ToArray());
                string digitsMn = new string(parts[1].Where(char.IsDigit).ToArray());
                if (int.TryParse(digitsHr, out int hr) && int.TryParse(digitsMn, out int mn)
                    && hr >= 0 && hr <= 23 && mn >= 0 && mn <= 59)
                    return (hr.ToString(), mn.ToString());
            }
        }
        int total = fallbackHr * 60 + fallbackMn;
        total = ((total % 1440) + 1440) % 1440;
        return ((total / 60).ToString(), (total % 60).ToString());
    }

    /// <summary>
    /// Parses a "from-to" hour window for range CRONs. Falls back (and never
    /// emits a reversed range) when either side is missing or malformed.
    /// </summary>
    private static (string FromHr, string ToHr) ParseHourWindow(string fromValue, string toValue, int fallbackFromHr, int fallbackToHr)
    {
        var (fromHr, _) = ParseClockTime(fromValue, fallbackFromHr, 0);
        var (toHr, _) = ParseClockTime(toValue, fallbackToHr, 0);
        if (int.Parse(toHr) < int.Parse(fromHr))
        {
            var (fbFrom, _) = ParseClockTime(null, fallbackFromHr, 0);
            var (fbTo, _) = ParseClockTime(null, fallbackToHr, 0);
            if (int.Parse(fbTo) < int.Parse(fbFrom))
                fbTo = fbFrom;
            return (fbFrom, fbTo);
        }
        return (fromHr, toHr);
    }

    #region Fingerprint Machine Jobs Start ====================================
    public async Task<string> PullAllMachinesAttendance()
    {
        string msg = string.Empty;
        try
        {
            var machines = await _attendanceMachineService.GetActiveMachinesAsync();
            if (machines == null || !machines.Any())
            {
                return "No active attendance machines found.";
            }

            foreach (var machine in machines.Where(m => m.IsActive))
            {
                var result = await _attendanceMachineService.PullAttendanceFromMachineAsync(machine.Id);
                msg += $"[{machine.Name}] {result.Message} ";
            }
        }
        catch (Exception ex)
        {
            msg = "Exception: " + ex.Message;
        }
        return msg;
    }

    public async Task<string> CheckAllMachinesHealth()
    {
        string msg = string.Empty;
        try
        {
            var machines = await _attendanceMachineService.GetActiveMachinesAsync();
            if (machines == null || !machines.Any())
            {
                return "No active attendance machines found.";
            }

            foreach (var machine in machines.Where(m => m.IsActive))
            {
                var status = await _attendanceMachineService.GetMachineHealthAsync(machine.Id);
                msg += $"[{machine.Name}] {(status.IsOnline ? "Online" : "Offline")} ";
            }
        }
        catch (Exception ex)
        {
            msg = "Exception: " + ex.Message;
        }
        return msg;
    }

    public async Task<string> SyncAllMachinesUsers()
    {
        string msg = string.Empty;
        try
        {
            var machines = await _attendanceMachineService.GetActiveMachinesAsync();
            if (machines == null || !machines.Any())
            {
                return "No active attendance machines found.";
            }

            foreach (var machine in machines.Where(m => m.IsActive))
            {
                var result = await _attendanceMachineService.SyncUsersToMachineAsync(machine.Id);
                msg += $"[{machine.Name}] {result.Message} ";
            }
        }
        catch (Exception ex)
        {
            msg = "Exception: " + ex.Message;
        }
        return msg;
    }
    #endregion Fingerprint Machine Jobs Finished xxxxxxxxxxxxxxxxxxxxxxxxxxxxxx

    #region CheckIn SMS Section Start===========================================
    [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 1800)]
    public async Task<string> SendCheckInSMS()
    {
        string msg = string.Empty;
        var currentMonthHolidays = await _offDayManager.GetMonthlyHolidaysAsync(DateTime.Now.ToString("MMyyyy"));
        if (currentMonthHolidays != null && currentMonthHolidays.Count > 0)
        {
            foreach (var holiday in currentMonthHolidays)
            {
                if (holiday.ToString("ddMMyyyy") == DateTime.Now.ToString("ddMMyyyy"))
                {
                    msg = "Today is offday";
                    return msg;
                }
            }
        }


        SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
        if (setupMobileSMS != null)
        {
            try
            {
                if (setupMobileSMS.SMSService == true)
                {
                    if (setupMobileSMS.CheckInSMSService == true)
                    {
                        if (setupMobileSMS.CheckInSMSServiceForEmployees == true)
                        {
                            await CheckInSMSSendDailyAttendanceEmployee();
                        }
                        if (setupMobileSMS.CheckInSMSServiceForGirlsStudent == true)
                        {
                            await CheckInSMSSendDailyAttendanceStudentGirls();
                        }
                        if (setupMobileSMS.CheckInSMSServiceForMaleStudent == true)
                        {
                            await CheckInSMSSendDailyAttendanceStudentBoys();
                        }
                        msg = "CheckIn SMS Service has been started.";
                    }
                }
                else
                {
                    msg = "SMS Service is Off";
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        return msg;
    }

    private async Task<IActionResult> CheckInSMSSendDailyAttendanceStudentBoys()
    {
        var attendanceSMSSetup = await _setupMobileSMSManager.GetByIdAsync(1);
        if (attendanceSMSSetup.CheckInSMSService == false)
        {
            return Ok("CheckIn SMS Service is Inactive");
        }
        if (attendanceSMSSetup.CheckInSMSServiceForMaleStudent == false)
        {
            return Ok("CheckIn SMS Service for Boys is Inactive");
        }
        string instituteShortName = await GetInstituteShortNameAsync();
        if (attendanceSMSSetup.CheckInSMSServiceForMaleStudent == true)
        {
            List<Tran_MachineRawPunch> todaysAllCheckInAttendance = await _attendanceMachineManager.GetAllAttendanceByDateAsync(DateTime.Today);

            try
            {
                if (todaysAllCheckInAttendance != null && todaysAllCheckInAttendance.Count > 0)
                {
                    foreach (Tran_MachineRawPunch attendance in todaysAllCheckInAttendance)
                    {
                        Student student = await _studentManager.GetStudentByAttendancePinAsync(attendance.CardNo.Trim());

                        if (student == null || student.GenderId != 1 || student.Status == false || student.SMSService == false)
                        {
                            continue;
                        }
                        else
                        {
                            string smsType = "CheckIn";
                            string phoneNumber = student.GuardianPhone != null ? student.GuardianPhone : student.PhoneNo != null ? student.PhoneNo : string.Empty;
                            if (string.IsNullOrEmpty(phoneNumber))
                            {
                                continue;
                            }
                            else
                            {
                                bool isAlreadySMSSent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, DateTime.Now.ToString("dd-MM-yyyy"));
                                if (isAlreadySMSSent)
                                {
                                    continue;
                                }
                                else
                                {
                                    string studentName = !string.IsNullOrEmpty(student.NameBangla) ? student.NameBangla : student.Name;
                                    string smsText = AttendanceSmsText.CheckIn(studentName, attendance.PunchDatetime.ToString("hh:mm tt"), instituteShortName);
                                    if (PhoneNumberValidate(phoneNumber) == false)
                                    {
                                        continue;
                                    }

                                    bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                                    if (isSMSSent)
                                    {
                                        PhoneSMS phoneSMS = new PhoneSMS()
                                        {
                                            Text = smsText,
                                            MobileNumber = phoneNumber,
                                            SMSType = smsType,
                                            CreatedBy = "Automation",
                                            CreatedAt = DateTime.Now,
                                            EditedBy = "Automation",
                                            EditedAt = DateTime.Now,
                                            MACAddress = MACService.GetMAC()
                                        };
                                        bool isSave = await _phoneSMSManager.AddAsync(phoneSMS);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }


        return Ok();
    }

    private async Task<IActionResult> CheckInSMSSendDailyAttendanceStudentGirls()
    {

        var attendanceSMSSetup = await _setupMobileSMSManager.GetByIdAsync(1);
        if (attendanceSMSSetup.CheckInSMSService == false)
        {
            return Ok("CheckIn SMS Service is Inactive");
        }
        if (attendanceSMSSetup.CheckInSMSServiceForGirlsStudent == false)
        {
            return Ok("CheckIn SMS Service for Girls is Inactive");
        }
        string instituteShortName = await GetInstituteShortNameAsync();
        if (attendanceSMSSetup.CheckInSMSServiceForGirlsStudent == true)
        {
            var todaysAllCheckInAttendance = await _attendanceMachineManager.GetAllAttendanceByDateAsync(DateTime.Today);
            try
            {
                if (todaysAllCheckInAttendance != null && todaysAllCheckInAttendance.Count > 0)
                {
                    foreach (Tran_MachineRawPunch attendance in todaysAllCheckInAttendance)
                    {
                        Student student = await _studentManager.GetStudentByAttendancePinAsync(attendance.CardNo.Trim());

                        if (student == null || student.GenderId != 2 || student.Status == false || student.SMSService != true)
                        {
                            continue;
                        }
                        else
                        {
                            string smsType = "CheckIn";
                            string phoneNumber = student.GuardianPhone ?? (student.PhoneNo != null ? student.PhoneNo : string.Empty);
                            if (string.IsNullOrEmpty(phoneNumber))
                            {
                                continue;
                            }
                            else
                            {
                                bool isAlreadySMSSent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, DateTime.Now.ToString("dd-MM-yyyy"));
                                if (isAlreadySMSSent)
                                {
                                    continue;
                                }
                                else
                                {
                                    string studentName = !string.IsNullOrEmpty(student.NameBangla) ? student.NameBangla : student.Name;
                                    string smsText = AttendanceSmsText.CheckIn(studentName, attendance.PunchDatetime.ToString("hh:mm tt"), instituteShortName);
                                    if (PhoneNumberValidate(phoneNumber) == false)
                                    {
                                        continue;
                                    }
                                    bool isAlreadySMSSent2nd = await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, DateTime.Now.ToString("dd-MM-yyyy"));
                                    if (isAlreadySMSSent2nd) { continue; }
                                    bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                                    if (isSMSSent)
                                    {
                                        PhoneSMS phoneSMS = new PhoneSMS()
                                        {
                                            Text = smsText,
                                            MobileNumber = phoneNumber,
                                            SMSType = smsType,
                                            CreatedBy = "Automation",
                                            CreatedAt = DateTime.Now,
                                            EditedBy = "Automation",
                                            EditedAt = DateTime.Now,
                                            MACAddress = MACService.GetMAC()
                                        };
                                        bool isSave = await _phoneSMSManager.AddAsync(phoneSMS);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }
        return Ok();
    }

    private async Task<IActionResult> CheckInSMSSendDailyAttendanceEmployee()
    {
        var attendanceSMSSetup = await _setupMobileSMSManager.GetByIdAsync(1);
        if (attendanceSMSSetup.CheckInSMSService == false)
        {
            return Ok("CheckIn SMS Service is Inactive");
        }
        if (attendanceSMSSetup.CheckInSMSServiceForEmployees == false)
        {
            return Ok("CheckIn SMS Service for Employees is Inactive");
        }
        string instituteShortName = await GetInstituteShortNameAsync();
        if (attendanceSMSSetup.CheckInSMSServiceForEmployees == true)
        {
            var todaysAllAttendance = await _attendanceMachineManager.GetEmpCheckinDataByDateAsync(DateTime.Now.ToString("dd-MM-yyyy"));

            if (todaysAllAttendance.Count > 0)
            {

                try
                {
                    string phoneNumber = string.Empty;
                    string smsText = string.Empty;
                    string smsType = "CheckIn";
                    string employeeName = string.Empty;
                    string attTime = string.Empty;
                    foreach (var att in todaysAllAttendance)
                    {
                        Employee empObject = await _employeeManager.GetByIdAsync(Convert.ToInt32(att.CardNo.Trim()));
                        if (empObject == null)
                        {
                            continue;
                        }
                        if (empObject != null || empObject.Status != false)
                        {
                            phoneNumber = empObject.Phone;

                            bool isSMSAlredySent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, DateTime.Now.ToString("dd-MM-yyyy"));
                            if (isSMSAlredySent)
                            {
                                continue;
                            }
                            else
                            {
                                employeeName = !string.IsNullOrEmpty(empObject.EmployeeNameBangla) ? empObject.EmployeeNameBangla : empObject.EmployeeName;
                                attTime = att.PunchDatetime.ToString("hh:mm tt");
                                smsText = AttendanceSmsText.CheckIn(employeeName, attTime, instituteShortName);

                                if (PhoneNumberValidate(phoneNumber) == false)
                                {
                                    continue;
                                }
                                bool isSend = await MobileSMS.SendSMS(phoneNumber, smsText);
                                if (isSend)
                                {
                                    PhoneSMS phoneSMS = new PhoneSMS()
                                    {
                                        Text = smsText,
                                        CreatedAt = DateTime.Now,
                                        CreatedBy = "Automation",
                                        EditedAt = DateTime.Now,
                                        EditedBy = "Automation",
                                        MobileNumber = phoneNumber,
                                        MACAddress = MACService.GetMAC(),
                                        SMSType = smsType
                                    };
                                    await _phoneSMSManager.AddAsync(phoneSMS);
                                }
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    throw;
                }
                return Ok();
            }
        }

        return Ok("No Data");

    }
    #endregion CheckIn SMS Section Finished xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx

    #region CheckOut SMS Section Start =========================================
    [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 1800)]
    public async Task<IActionResult> SendCheckOutSMS()
    {
        string msg = string.Empty;
        var currentMonthHolidays = await _offDayManager.GetMonthlyHolidaysAsync(DateTime.Now.ToString("MMyyyy"));
        if (currentMonthHolidays != null && currentMonthHolidays.Count > 0)
        {
            foreach (var holiday in currentMonthHolidays)
            {
                if (holiday.ToString("ddMMyyyy") == DateTime.Now.ToString("ddMMyyyy"))
                {
                    msg = "Today is offday";
                    return BadRequest(msg);
                }
            }
        }

        SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
        if (setupMobileSMS.CheckOutSMSService == true)
        {
            if (setupMobileSMS.CheckOutSMSServiceForEmployees == true)
            {
                await CheckOutSMSSendDailyAttendanceEmployees();
            }
            if (setupMobileSMS.CheckOutSMSServiceForGirlsStudent == true)
            {
                await CheckOutSMSSendDailyAttendanceGirls();
            }
            if (setupMobileSMS.CheckOutSMSServiceForMaleStudent == true)
            {
                await CheckOutSMSSendDailyAttendanceBoys();
            }
        }
        return Ok("Send Chechout sms completed");
    }
    private async Task<IActionResult> CheckOutSMSSendDailyAttendanceBoys()
    {
        string instituteShortName = await GetInstituteShortNameAsync();
        DateTime date = DateTime.Today;
        List<Tran_MachineRawPunch> todaysCheckOutAttendances = new List<Tran_MachineRawPunch>();
        todaysCheckOutAttendances = await _attendanceMachineManager.GetCheckOutDataByDateAsync(date.ToString("dd-MM-yyyy"));
        try
        {
            if (todaysCheckOutAttendances != null || todaysCheckOutAttendances.Count > 0)
            {
                foreach (Tran_MachineRawPunch attendance in todaysCheckOutAttendances)
                {
                    //if (attendance.CardNo.Length != 8)
                    //{
                    //    continue;
                    //}
                    Student student = await _studentManager.GetStudentByAttendancePinAsync(attendance.CardNo.Trim());
                    if (student == null)
                    {
                        continue;
                    }
                    if (student.GenderId != 1 || student.Status == false)
                    {
                        continue;
                    }
                    else
                    {
                        string phoneNumber = !string.IsNullOrEmpty(student.GuardianPhone) ? student.GuardianPhone : !string.IsNullOrEmpty(student.PhoneNo) ? student.PhoneNo : string.Empty;
                        if (string.IsNullOrEmpty(phoneNumber))
                        {
                            continue;
                        }
                        else
                        {
                            string smsType = "CheckOut";
                            bool isAlreadySent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, date.ToString("dd-MM-yyyy"));
                            if (isAlreadySent)
                            {
                                continue;
                            }
                            else
                            {
                                string studentName = !string.IsNullOrEmpty(student.NameBangla) ? student.NameBangla : student.Name;
                                string smsText = AttendanceSmsText.CheckOut(studentName, attendance.PunchDatetime.ToString("hh:mm tt"), instituteShortName);
                                bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                                if (isSMSSent)
                                {
                                    PhoneSMS phoneSMS = new PhoneSMS()
                                    {
                                        Text = smsText,
                                        MobileNumber = phoneNumber,
                                        SMSType = smsType,
                                        CreatedBy = "Automation",
                                        CreatedAt = DateTime.Now,
                                        MACAddress = MACService.GetMAC()
                                    };
                                    bool isSaved = await _phoneSMSManager.AddAsync(phoneSMS);
                                    continue;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception)
        {

        }
        return Ok();
    }

    private async Task<IActionResult> CheckOutSMSSendDailyAttendanceGirls()
    {
        string instituteShortName = await GetInstituteShortNameAsync();
        DateTime date = DateTime.Today;
        List<Tran_MachineRawPunch> todaysCheckOutAttendances;
        todaysCheckOutAttendances = await _attendanceMachineManager.GetCheckOutDataByDateAsync(date.ToString("dd-MM-yyyy"));
        try
        {
            if (todaysCheckOutAttendances != null)
            {
                foreach (Tran_MachineRawPunch attendance in todaysCheckOutAttendances)
                {
                    //if (attendance.CardNo.Length != 8)
                    //{
                    //    continue;
                    //}
                    Student student = await _studentManager.GetStudentByAttendancePinAsync(attendance.CardNo.Trim());
                    if (student == null)
                    {
                        continue;
                    }
                    if (student.GenderId == 1)
                    {
                        continue;
                    }
                    else
                    {
                        string phoneNumber = !string.IsNullOrEmpty(student.GuardianPhone) ? student.GuardianPhone : !string.IsNullOrEmpty(student.PhoneNo) ? student.PhoneNo : string.Empty;
                        if (string.IsNullOrEmpty(phoneNumber))
                        {
                            continue;
                        }
                        else
                        {
                            string smsType = "CheckOut";
                            bool isAlreadySent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, date.ToString("dd-MM-yyyy"));
                            if (isAlreadySent)
                            {
                                continue;
                            }
                            else
                            {
                                string studentName = !string.IsNullOrEmpty(student.NameBangla) ? student.NameBangla : student.Name;
                                string smsText = AttendanceSmsText.CheckOut(studentName, attendance.PunchDatetime.ToString("hh:mm tt"), instituteShortName);
                                bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                                if (isSMSSent)
                                {
                                    PhoneSMS phoneSMS = new PhoneSMS()
                                    {
                                        Text = smsText,
                                        MobileNumber = phoneNumber,
                                        SMSType = smsType,
                                        CreatedBy = "Automation",
                                        CreatedAt = DateTime.Now,
                                        MACAddress = MACService.GetMAC()
                                    };
                                    bool isSaved = await _phoneSMSManager.AddAsync(phoneSMS);
                                    continue;
                                }
                            }
                        }
                    }
                }
            }
        }
        catch (Exception)
        {

            throw;
        }
        return Ok();
    }

    private async Task<IActionResult> CheckOutSMSSendDailyAttendanceEmployees()
    {
        string instituteShortName = await GetInstituteShortNameAsync();
        DateTime date = DateTime.Today;
        List<Tran_MachineRawPunch> todaysCheckOutAttendances = new List<Tran_MachineRawPunch>();
        todaysCheckOutAttendances = await _attendanceMachineManager.GetCheckOutDataByDateAsync(date.ToString("dd-MM-yyyy"));
        try
        {
            if (todaysCheckOutAttendances != null || todaysCheckOutAttendances.Count > 0)
            {
                foreach (Tran_MachineRawPunch attendance in todaysCheckOutAttendances)
                {
                    Employee objEmployee = await _employeeManager.GetByIdAsync(Convert.ToInt32(attendance.CardNo.Trim()));

                    if (objEmployee == null || objEmployee.Status != true)
                    {
                        continue;
                    }
                    else
                    {
                        string phoneNumber = objEmployee.Phone;
                        string smsType = "CheckOut";
                        bool isAlreadySent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, date.ToString("dd-MM-yyyy"));
                        if (isAlreadySent)
                        {
                            continue;
                        }
                        else
                        {
                            string empName = !string.IsNullOrEmpty(objEmployee.EmployeeNameBangla) ? objEmployee.EmployeeNameBangla : objEmployee.EmployeeName;
                            string smsText = AttendanceSmsText.CheckOut(empName, attendance.PunchDatetime.ToString("hh:mm tt"), instituteShortName);
                            bool isSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                            if (isSent)
                            {
                                PhoneSMS phoneSMS = new PhoneSMS()
                                {
                                    Text = smsText,
                                    MobileNumber = phoneNumber,
                                    SMSType = smsType,
                                    CreatedBy = "Automation",
                                    CreatedAt = DateTime.Now,
                                    MACAddress = MACService.GetMAC()
                                };
                                bool isSaved = await _phoneSMSManager.AddAsync(phoneSMS);
                                continue;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception)
        {


        }

        return Ok();
    }
    #endregion CheckOut SMS Finished XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX

    #region Summary SMS Region Start Here ======================================

    [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 1800)]
    public async Task<IActionResult> SMSSendDailyAttendanceSummary()
    {
        var currentMonthHolidays = await _offDayManager.GetMonthlyHolidaysAsync(DateTime.Now.ToString("MMyyyy"));
        if (currentMonthHolidays != null && currentMonthHolidays.Count > 0)
        {
            foreach (var holiday in currentMonthHolidays)
            {
                if (holiday.ToString("ddMMyyyy") == DateTime.Now.ToString("ddMMyyyy"))
                {
                    return BadRequest("Today is offday");
                }
            }
        }

        SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
        if (setupMobileSMS.CheckInSMSSummary == false)
        {
            return BadRequest();
        }
        if (setupMobileSMS.CheckInSMSSummary == true)
        {
            int totalEmployee = 0;
            int totalStudent = 0;
            int totalGirlsStudent = 0;
            int totalBoysStudent = 0;
            try
            {
                DateTime tDate = DateTime.Today;
                var allCheckInAttendance = await _attendanceMachineManager.GetCheckinDataByDateAsync(tDate.ToString("dd-MM-yyyy"));
                if (allCheckInAttendance != null && allCheckInAttendance.Count > 0)
                {
                    var students = await _studentManager.GetAllAsync();
                    var employees = await _employeeManager.GetAllAsync();

                    // Count PEOPLE, not punches: the machine sends every punch, so a student who
                    // punched three times used to be counted three times (totals above the number
                    // of students). Each active person counts once if any of their PINs punched
                    // today, matched by the same rules as the attendance screens (leading-zero
                    // tolerant; students by MachineUserId / UniqueId / roll, employees by
                    // MachineUserId / Id).
                    var punchedPins = allCheckInAttendance
                        .Select(a => AttendancePinMatcher.Normalize(a.CardNo))
                        .Where(pin => pin != null)
                        .ToHashSet();

                    bool Punched(params string[] pins) =>
                        pins.Any(pin => { var n = AttendancePinMatcher.Normalize(pin); return n != null && punchedPins.Contains(n); });

                    var presentStudents = students
                        .Where(s => s.Status == true && Punched(AttendancePinMatcher.StudentPins(s.MachineUserId, s.UniqueId, s.ClassRoll)))
                        .ToList();
                    totalBoysStudent = presentStudents.Count(s => s.GenderId == 1);
                    totalGirlsStudent = presentStudents.Count(s => s.GenderId == 2);
                    totalStudent = totalBoysStudent + totalGirlsStudent;

                    totalEmployee = employees
                        .Count(e => e.Status && Punched(e.MachineUserId, e.Id.ToString()));

                    string msgText = string.Empty;
                    var instituteInfo = await _instituteManager.GetAllAsync();
                    msgText = $"Attendance Summary ({DateTime.Today.ToString("dd MMM yyyy")}):\n" +
                        $"Employees: {totalEmployee} \n" +
                        $"Students:({totalBoysStudent}+{totalGirlsStudent})= {totalStudent} \n" +
                        $"-" + instituteInfo.FirstOrDefault()?.ShortName;

                    if (totalStudent <= 0)
                    {
                        msgText = "Your attendance machine is off or disconnected!";
                    }

                    //Email Send
                    string toEmailString = await _paramBusConfigManager.GetValueByParamSL(11);
                    if (toEmailString != null)
                    {
                        string[] toEmail = toEmailString.Split(',');
                        // string emailSubject = "Todays attended report summary";
                        string mailBody = msgText;
                        int i = 0;

                        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images","Institute");
                        var attendanceSummary = new AttendanceSummary()
                        {                            
                            BackgroundImageUrl = Path.Combine(filePath, instituteInfo.FirstOrDefault()?.Logo ?? string.Empty),
                            InstituteName = instituteInfo.FirstOrDefault()?.Name,
                            AttendanceDate = DateTime.Now.Date.ToString("dd MMM yyyy"),
                            BoysCount = totalBoysStudent.ToString(),
                            GirlsCount = totalGirlsStudent.ToString(),
                            TotalCount = (totalBoysStudent+totalGirlsStudent).ToString(),
                            EmployeesCount = totalEmployee.ToString(),
                        };
                        foreach (var item in toEmail)
                        {
                            var isSendEmail = EmailService.SendAttendanceEmail(toEmail[i], $"Todays({DateTime.Today.ToString("dd MMM yyyy")}) attended report summary",attendanceSummary);
                            i++;
                        }
                    }

                    //Phone SMS Send
                    string phoneNumberString = await _paramBusConfigManager.GetValueByParamSL(10);
                    if (phoneNumberString != null)
                    {
                        string[] phoneNumber = phoneNumberString.Split(',');
                        string smsType = "CheckIn Summary";
                        if (phoneNumber.Length > 0)
                        {
                            foreach (var num in phoneNumber)
                            {
                                bool isAlreadySent = !SmsSendGate.TryClaim(num, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(num, smsType, DateTime.Today.ToString("dd-MM-yyyy"));
                                if (isAlreadySent)
                                {
                                    continue;
                                }
                                bool isSend = await MobileSMS.SendSMS(num, msgText);
                                if (isSend)
                                {
                                    PhoneSMS phoneSMS = new()
                                    {
                                        Text = msgText,
                                        CreatedAt = DateTime.Now,
                                        CreatedBy = "Automation",
                                        EditedBy = "Automation",
                                        EditedAt = DateTime.Now,
                                        MobileNumber = num,
                                        MACAddress = MACService.GetMAC(),
                                        SMSType = smsType
                                    };
                                    try
                                    {
                                        await _phoneSMSManager.AddAsync(phoneSMS);
                                    }
                                    catch (Exception)
                                    {
                                        throw;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
        }

        return Ok();

    }
    #endregion Summary SMS Region Finished Here XXXXXXXXXXXXXXXXXXXXXXX


    #region Absent Student Notification by SMS Start here ======================
    [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 1800)]
    public async Task<IActionResult> SendAbsentNotificationSMS()
    {

        string msg = string.Empty;
        var currentMonthHolidays = await _offDayManager.GetMonthlyHolidaysAsync(DateTime.Now.ToString("MMyyyy"));
        if (currentMonthHolidays != null && currentMonthHolidays.Count > 0)
        {
            foreach (var holiday in currentMonthHolidays)
            {
                if (holiday.ToString("ddMMyyyy") == DateTime.Now.ToString("ddMMyyyy"))
                {
                    msg = "Today is offday";
                    return BadRequest(msg);
                }
            }
        }

        DateTime tDate = DateTime.Today;
        var allCheckInAttendance = await _attendanceMachineManager.GetCheckinDataByDateAsync(tDate.ToString("dd-MM-yyyy"));

        if (allCheckInAttendance != null && allCheckInAttendance.Count > 10)
        {
            SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
            if (setupMobileSMS.AbsentNotification == true)
            {
                if (setupMobileSMS.AbsentNotificationStudent == true)
                {
                    await AbsentStudentSendSMS();
                }
                if (setupMobileSMS.AbsentNotificationEmployee == true)
                {
                    await AbsentEmployeeSendSMS();
                }
            }
        }
        return Ok(msg);
    }

    private async Task<IActionResult> AbsentStudentSendSMS()
    {
        string instituteShortName = await GetInstituteShortNameAsync();
        string date = DateTime.Now.ToString("dd-MM-yyyy");
        List<Student> absentStudents = await _attendanceMachineManager.GetTodaysAbsentStudentAsync(date);
        List<Student> totalStudent = (List<Student>)await _studentManager.GetAllAsync();

        if (absentStudents == null || absentStudents.Count <= 0)
        {
            return null;
        }
        else
        {
            try
            {
                foreach (Student student in absentStudents)
                {
                    if (student.Status == false)
                    {
                        continue;
                    }
                    string phoneNumber = student.GuardianPhone != null ? student.GuardianPhone : student.PhoneNo != null ? student.PhoneNo : string.Empty;

                    if (string.IsNullOrEmpty(phoneNumber))
                    {
                        continue;
                    }
                    string studentName = student.NameBangla != null ? student.NameBangla : student.Name != null ? student.Name : string.Empty;
                    string smsType = "absent";
                    bool isAlreadySMSSent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, date);
                    if (isAlreadySMSSent)
                    {
                        continue;
                    }
                    string smsText = AttendanceSmsText.AbsentToday(studentName, DateTime.Now.ToString("dd MMM yyyy"), instituteShortName);
                    bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                    if (isSMSSent)
                    {
                        PhoneSMS phoneSMS = new PhoneSMS()
                        {
                            Text = smsText,
                            CreatedAt = DateTime.Now,
                            CreatedBy = "Automation",
                            MobileNumber = phoneNumber,
                            MACAddress = MACService.GetMAC(),
                            SMSType = smsType
                        };
                        await _phoneSMSManager.AddAsync(phoneSMS);
                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        return Ok();
    }
    #endregion Absent Student Notification by SMS Finished here xxxxxxxxxxxxxxxxxxx

    #region Absent Employee Notification
    private async Task<IActionResult> AbsentEmployeeSendSMS()
    {
        string instituteShortName = await GetInstituteShortNameAsync();
        string date = DateTime.Now.ToString("dd-MM-yyyy");
        List<Employee> absentEmployees = await _attendanceMachineManager.GetTodaysAbsentEmployeeAsync(date);
        if (absentEmployees == null || absentEmployees.Count <= 0)
        {
            return null;
        }
        else
        {
            try
            {
                foreach (var employee in absentEmployees)
                {
                    if (employee.Status != true)
                    {
                        continue;
                    }

                    string phoneNumber = employee.Phone;
                    if (string.IsNullOrEmpty(phoneNumber))
                    {
                        continue;
                    }
                    string employeeName = employee.EmployeeName;
                    if (string.IsNullOrEmpty(employeeName))
                    {
                        continue;
                    }
                    string smsType = "absent";
                    bool isAlreadySMSSent = !SmsSendGate.TryClaim(phoneNumber, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(phoneNumber, smsType, date);
                    if (isAlreadySMSSent)
                    {
                        continue;
                    }
                    string smsText = employeeName + " is not in school today.";
                    bool isSMSSent = await MobileSMS.SendSMS(phoneNumber, smsText);
                    if (isSMSSent)
                    {
                        PhoneSMS phoneSMS = new PhoneSMS()
                        {
                            Text = smsText,
                            CreatedAt = DateTime.Now,
                            CreatedBy = "Automation",
                            EditedAt = DateTime.Now,
                            EditedBy = "Automation",
                            MobileNumber = phoneNumber,
                            MACAddress = MACService.GetMAC(),
                            SMSType = smsType
                        };
                        await _phoneSMSManager.AddAsync(phoneSMS);
                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        return Ok();
    }
    #endregion Absent Employee Notification

    #region SMS Generate Section Start Here ====================================
    /// <summary>
    /// The institute suffix for outgoing SMS ("-ShortName"). Resolved per job
    /// run from the Institute row so each deployment signs with its own name -
    /// a hard-coded name here leaks one client's identity into every other
    /// client's SMS. Falls back to Name, then to no suffix.
    /// </summary>
    private async Task<string> GetInstituteShortNameAsync()
    {
        return AttendanceSmsText.DisplayName(await _instituteManager.GetFirstOrDefaultAsync());
    }

    // SMS wording lives in the shared AttendanceSmsText composer (same code the
    // dry-run test page previews); the per-job institute name is resolved via
    // GetInstituteShortNameAsync() above and passed in at each call site.
    #endregion SMS Generate Section Finished Here XXXXXXXXXXXXXXXXXXXXXXXXXXXXXX

    private bool PhoneNumberValidate(string phoneNumber)
    {
        long pNumber = Convert.ToInt64(phoneNumber.Trim());
        if (pNumber >= 01300000000 && pNumber <= 01999999999)
        {
            return true;
        }
        return false;
    }

    #region Income SMS===========================================================
    #region Daily Student Collection ============================================

    [Hangfire.DisableConcurrentExecution(timeoutInSeconds: 1800)]
    public async Task<IActionResult> SendDailyCollectionSMS()
    {
        var currentMonthHolidays = await _offDayManager.GetMonthlyHolidaysAsync(DateTime.Now.ToString("MMyyyy"));
        if (currentMonthHolidays != null && currentMonthHolidays.Count > 0)
        {
            foreach (var holiday in currentMonthHolidays)
            {
                if (holiday.ToString("ddMMyyyy") == DateTime.Now.ToString("ddMMyyyy"))
                {
                    return BadRequest("Today is offday");
                }
            }
        }

        SetupMobileSMS setupMobileSMS = await _setupMobileSMSManager.GetByIdAsync(1);
        if (setupMobileSMS.DailyCollectionSMSService == false)
        {
            return BadRequest();
        }
        try
        {
            if (setupMobileSMS.DailyCollectionSMSService)
            {
                var paymentsSummery = await _studentPaymentManager.GetStudentPaymentSummerySMS_VMsAsync(DateTime.Today);
                if (paymentsSummery != null)
                {
                    StudentPaymentSummerySMS_VM studentPaymentSummerySMS_VM = paymentsSummery.FirstOrDefault();
                    var instituteInfo = await _instituteManager.GetAllAsync();

                    string phoneNumberString = await _paramBusConfigManager.GetValueByParamSL(12);
                    if (phoneNumberString != null)
                    {
                        string[] phoneNumber = phoneNumberString.Split(',');
                        string smsType = "Collection_sum";
                        string smsText = $"Payment Collection ({DateTime.Today.ToString("dd MMM yyyy")}):\n" +
                            $"Residential: {studentPaymentSummerySMS_VM.ResidentialPayment}\n" +
                            $"Non-Residential:{studentPaymentSummerySMS_VM.NonResidentialPayment} \n" +
                            $"Total = {studentPaymentSummerySMS_VM.ResidentialPayment + studentPaymentSummerySMS_VM.NonResidentialPayment}\n" +
                            $"-" + instituteInfo.FirstOrDefault()?.Name;

                        foreach (var num in phoneNumber)
                        {
                            bool isAlreadySent = !SmsSendGate.TryClaim(num, smsType) || await _phoneSMSManager.IsSMSSendForAttendance(num, smsType, DateTime.Today.ToString("dd-MM-yyyy"));
                            if (!isAlreadySent)
                            {
                                bool isSend = await MobileSMS.SendSMS(num, smsText);
                                if (isSend)
                                {
                                    PhoneSMS phoneSMS = new()
                                    {
                                        Text = smsText,
                                        CreatedAt = DateTime.Now,
                                        CreatedBy = "Automation",
                                        MobileNumber = num,
                                        MACAddress = MACService.GetMAC(),
                                        SMSType = smsType
                                    };
                                    await _phoneSMSManager.AddAsync(phoneSMS);
                                }
                            }
                        }
                    }
                }
            }

        }
        catch (Exception)
        {
            throw;
        }

        return null;
    }
    #endregion Daily Student Collection XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX
    #endregion Income SMS XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX

    #region Expense SMS =========================================================
    #endregion Expense SMS XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX
}