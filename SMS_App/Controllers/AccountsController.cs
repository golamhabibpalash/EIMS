using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.Entities;
using SMS_App.Configurations;
using SMS_App.Utilities.EmailServices;
using SMS_App.Utilities.LoggerService;
using SMS_App.Utilities.MACIPServices;
using SMS_App.Utilities.ShortMessageService;
using SMS_App.ViewModels.AdministrationVM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Net.Mail;
using SMS_App.Utilities.GeoRestriction;

namespace SMS_App.Controllers;

[Authorize(Roles = "SuperAdmin")]
public class AccountsController : Controller
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly SMS_App.Utilities.Accounts.IAccountAccessGate _accessGate;
    private readonly IStudentManager _studentManager;
    private readonly IEmployeeManager _employeeManager;
    private readonly IPhoneSMSManager _phoneSMSManager;
    private readonly IInstituteManager _instituteManager;
    private readonly ILogger<AccountsController> _logger;
    private readonly ILogManager _logManager;
    private readonly IAppLogger _appLogger;
    private readonly IMemoryCache _cache;
    private readonly SMS.BLL.MultiTenancy.ITenantContext _tenant;
    private readonly SMS_App.Utilities.Accounts.TwoFactorSettingsCache _twoFactorSettings;
    //private readonly ApplicationDbContext _context;

    public AccountsController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IStudentManager studentManager, IEmployeeManager employeeManager, RoleManager<IdentityRole> roleManager, IPhoneSMSManager phoneSMSManager, IInstituteManager instituteManager, ILogger<AccountsController> logger, ILogManager logManager, IMemoryCache cache, SMS.BLL.MultiTenancy.ITenantContext tenant, SMS_App.Utilities.Accounts.IAccountAccessGate accessGate, SMS_App.Utilities.Accounts.TwoFactorSettingsCache twoFactorSettings, IAppLogger appLogger = null)
    {
        _twoFactorSettings = twoFactorSettings;
        _accessGate = accessGate;
        _signInManager = signInManager;
        _userManager = userManager;
        _studentManager = studentManager;
        _employeeManager = employeeManager;
        _roleManager = roleManager;
        _phoneSMSManager = phoneSMSManager;
        _instituteManager = instituteManager;
        _logger = logger;
        _logManager = logManager;
        _cache = cache;
        _tenant = tenant;
        _appLogger = appLogger;
    }

    [HttpGet]
    [Authorize(Policy = "RegisterAccountsPolicy")]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Policy = "RegisterAccountsPolicy")]
    public async Task<IActionResult> Register(RegisterVM model)
    {
        if (ModelState.IsValid)
        {
            string userName = "";
            if (model.UserType == 's')
            {
                var student = await _studentManager.GetByIdAsync(model.ReferenceId);
                userName = student.ClassRoll.ToString();
            }
            else
            {
                userName = model.Email;
            }
            ApplicationUser user = new ApplicationUser
            {
                UserName = userName,
                Email = model.Email,
                EmailConfirmed = true,
                PhoneNumber = model.Phone,
                ReferenceId = model.ReferenceId,
                UserType = model.UserType
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            string roleName = model.UserType == 's' ? "Student" : model.UserType == 'e' ? "Teacher" : "Other";
            result = await _userManager.AddToRoleAsync(user, roleName);

            if (result.Succeeded)
            {
                return RedirectToAction("login", "Accounts");
                //return RedirectToAction("Confirmation", "Accounts", new { userId = user.Id});
            }
        }
        return View();
    }

    [Authorize(Policy = "UserListAccountsPolicy")]
    public IActionResult UserList()
    {
        if (TempData["msg"] != null)
        {
            ViewBag.msg = TempData["msg"].ToString();
        }
        var allUser = _userManager.Users;
        return View(allUser);
    }

    [Authorize(Roles = "SuperAdmin")]
    [Authorize(Policy = "EditUserAccountsPolicy")]
    public async Task<IActionResult> EditUser(string id)
    {
        ApplicationUser user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }
        EditUserVM editUserVM = new EditUserVM()
        {
            Id = user.Id,
            ReferenceId = user.ReferenceId,
            UserName = user.UserName,
            NormalizedEmail = user.NormalizedEmail,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            PhoneNumber = user.PhoneNumber,
            PhoneNumberConfirmed = user.PhoneNumberConfirmed,
            UserType = user.UserType
        };
        return View(editUserVM);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin")]
    [Authorize(Policy = "EditUserAccountsPolicy")]
    public async Task<IActionResult> EditUser(string id, EditUserVM model)
    {
        ApplicationUser user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        user.UserName = model.Email;
        user.NormalizedEmail = model.Email.ToUpper();
        user.Email = model.Email;
        user.EmailConfirmed = model.EmailConfirmed;
        user.PhoneNumber = model.PhoneNumber;
        user.PhoneNumberConfirmed = model.PhoneNumberConfirmed;
        user.ReferenceId = model.ReferenceId;
        user.UserType = model.UserType;

        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            TempData["msg"] = "User updated successfully.";
            return RedirectToAction("Userlist");
        }
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
        return View(model);
    }
    [HttpGet, AllowAnonymous]
    public IActionResult UserLogin()
    {
        return View();
    }

    /// <summary>
    /// Admin testing aid: sign in as another user without their password, so a
    /// SuperAdmin can verify exactly what a teacher/student sees. The original
    /// admin id is kept server-side in session (never in URLs or cookies the
    /// browser can forge); StopImpersonation restores it. Every switch is
    /// audit-logged. SuperAdmin-only, same gate as EditUser.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "SuperAdmin")]
    [Authorize(Policy = "EditUserAccountsPolicy")]
    public async Task<IActionResult> Impersonate(string id)
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("ImpersonatorId")))
        {
            TempData["msg"] = "Already testing as another user. Stop first to switch.";
            return RedirectToAction("UserList");
        }
        var target = await _userManager.FindByIdAsync(id);
        if (target == null)
        {
            return NotFound();
        }
        if (!await _accessGate.IsActiveAsync(target))
        {
            TempData["msg"] = "This user's student / employee record is inactive, so they cannot sign in.";
            return RedirectToAction("UserList");
        }
        var admin = await _userManager.GetUserAsync(User);
        HttpContext.Session.SetString("ImpersonatorId", admin.Id);
        HttpContext.Session.SetString("UserId", target.Id);
        await _signInManager.SignOutAsync();
        await _signInManager.SignInAsync(target, isPersistent: false);
        if (_appLogger != null)
        {
            await _appLogger.InfoAsync($"Impersonation started: {admin.UserName} is now testing as {target.UserName}.");
        }
        return RedirectToAction("Index", "Home");
    }

    // NOTE: intentionally AllowAnonymous. The class-level SuperAdmin gate would
    // lock out the very (non-admin) test user this must rescue. Safety comes
    // from the server-side session marker: without it this only redirects.
    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> StopImpersonation()
    {
        string adminId = HttpContext.Session.GetString("ImpersonatorId");
        if (string.IsNullOrEmpty(adminId))
        {
            return RedirectToAction("Index", "Home");
        }
        var admin = await _userManager.FindByIdAsync(adminId);
        HttpContext.Session.Remove("ImpersonatorId");
        if (admin == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
        var current = await _userManager.GetUserAsync(User);
        await _signInManager.SignOutAsync();
        await _signInManager.SignInAsync(admin, isPersistent: false);
        HttpContext.Session.SetString("UserId", admin.Id);
        if (_appLogger != null)
        {
            await _appLogger.InfoAsync($"Impersonation stopped: {admin.UserName} returned from testing as {current?.UserName}.");
        }
        return RedirectToAction("UserList");
    }

    [HttpPost, AllowAnonymous]
    [SignInEndpoint]
    public async Task<IActionResult> UserLogin(string userId)
    {
        ViewBag.userId = userId;
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.UserName.Trim().ToLower() == userId.Trim().ToLower());
        if (user != null)
        {
            if (user.EmailConfirmed == false)
            {
                ViewBag.msg = "Your verification is incomplete yet!";
            }
        }
        else
        {
            ViewBag.msg = "You are not registered yet!";
        }
        return View();
    }

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string ReturnUrl = null)
    {
        TempData["ReturnUrl"] = ReturnUrl;
        LoginVm model = new();
        return View(model);
    }

    [HttpPost, AllowAnonymous]
    [SignInEndpoint]
    public async Task<IActionResult> Login(LoginVm model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                //Checking the user is entering user/mobile/email/roll
                //01. If student enter with the currnet roll number
                // The username that worked (password right), for the two-step and redirect below.
                string signedInAs = null;
                async Task<Microsoft.AspNetCore.Identity.SignInResult> TrySignIn(string userName)
                {
                    var attempt = await _signInManager.PasswordSignInAsync(userName, model.Password, model.RememberMe, false);
                    if (attempt.Succeeded || attempt.RequiresTwoFactor) signedInAs = userName;
                    return attempt;
                }
                static bool Done(Microsoft.AspNetCore.Identity.SignInResult r) => r.Succeeded || r.RequiresTwoFactor;

                var result = await TrySignIn(model.AppUser);
                if (!Done(result))
                {
                    if (model.AppUser.Length == 7)
                    {
                        //search student with the roll number
                        Student existingStudent = await _studentManager.GetStudentByClassRollAsync(Convert.ToInt32(model.AppUser));
                        if (existingStudent != null)
                        {
                            result = await TrySignIn(existingStudent.UniqueId);
                        }
                    }

                    //02. Student ID typed with or without its leading zero ("0901..." vs "901...") -
                    //    the login username is the stored UniqueId, which may differ only by zeros.
                    var typedId = model.AppUser?.Trim();
                    if (!Done(result) && !string.IsNullOrEmpty(typedId) && typedId.All(char.IsDigit))
                    {
                        var studentById = await _studentManager.GetStudentByUniqueIdAsync(typedId);
                        if (studentById != null && studentById.UniqueId != typedId)
                        {
                            result = await TrySignIn(studentById.UniqueId);
                        }
                    }
                }
                // Password right and an authenticator app set up: the code is asked for next (TwoFactorController).
                if (result.RequiresTwoFactor)
                {
                    await _appLogger.InfoAsync($"{model.AppUser} entered the right password; two-step sign-in code asked for.");
                    return RedirectToAction("Verify", "TwoFactor", new { returnUrl = model.ReturnUrl, rememberMe = model.RememberMe });
                }
                if (result.Succeeded)
                {
                    var appUser = (signedInAs == null ? null : await _userManager.FindByNameAsync(signedInAs))
                                  ?? await _userManager.GetUserAsync(User);

                    // The school requires two-step sign-in for this role and no app is set up yet.
                    if (SMS.BLL.Managers.TwoFactor.TwoFactorRules.MustSetUp(
                            await _twoFactorSettings.GetAsync(), await _userManager.GetRolesAsync(appUser), appUser.TwoFactorEnabled))
                    {
                        await _appLogger.InfoAsync($"{model.AppUser} signed in and was sent to set up two-step sign-in.");
                        return RedirectToAction("Setup", "TwoFactor", new { required = true });
                    }

                    if (appUser.UserType == 's')
                    {
                        await _appLogger.InfoAsync($"{model.AppUser} is Succeeded to login and redirected to Student Profile.");
                        return RedirectToAction("profile", "students", new { id = appUser.ReferenceId });
                    }
                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl) && model.ReturnUrl != "/")
                    {
                        await _appLogger.InfoAsync($"{model.AppUser} is Succeeded to login and redirected to {model.ReturnUrl}");
                        return Redirect(model.ReturnUrl);
                    }
                    else
                    {   
                        await _appLogger.InfoAsync($"{model.AppUser} is Succeeded to login and redirected to home.");
                        return RedirectToAction("index", "home");
                    }
                }
                // Right password, but the linked student / employee is inactive (AppSignInManager).
                ModelState.AddModelError(string.Empty, result.IsNotAllowed
                    ? "Your account is inactive. Please contact the school office."
                    : result.IsLockedOut
                        ? "Too many wrong codes. This account is locked for a few minutes."
                        : "Invalid Login Attempt");
            }
            catch (Exception e)
            {
                ModelState.AddModelError("exception", e.Message);
                model.Error = e.Message;

                model.Error = e.Message;
                await _appLogger.ErrorAsync($"Error during login for user {User}", e.Message);
            }
        }
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> LogOut()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login", "Accounts");
    }
    
    [HttpGet]
    [AllowAnonymous]
    public IActionResult LockScreen()
    {
        var user = _userManager.GetUserAsync(User).Result;
        if (user != null)
        {
            ViewBag.UserName = user.UserName;
            ViewBag.UserImage = GetUserImage(user);
        }
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [SignInEndpoint]
    public async Task<IActionResult> UnLock(string password)
    {
        try
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "Session expired. Please login again." });
            }

            if (!await _accessGate.IsActiveAsync(user))
            {
                await _signInManager.SignOutAsync();
                return Json(new { success = false, message = "Your account is inactive. Please contact the school office." });
            }

            var isValidPassword = await _userManager.CheckPasswordAsync(user, password);
            if (isValidPassword)
            {
                await _signInManager.RefreshSignInAsync(user);
                return Json(new { success = true, redirectUrl = "/Home" });
            }

            return Json(new { success = false, message = "Invalid password" });
        }
        catch (Exception ex)
        {
            await _appLogger.ErrorAsync($"Unlock error: {ex.Message}", ex.Message);
            return Json(new { success = false, message = "An error occurred" });
        }
    }

    private string GetUserImage(ApplicationUser user)
    {
        if (user == null) return "/Images/Employee/maleEmployee.png";
        
        try
        {
            if (user.UserType == 's')
            {
                var student = _studentManager.GetByIdAsync(user.ReferenceId).Result;
                if (student != null && !string.IsNullOrEmpty(student.Photo))
                    return $"/Images/Student/Photo/{student.Photo}";
            }
            else if (user.UserType == 'e')
            {
                var employee = _employeeManager.GetByIdAsync(user.ReferenceId).Result;
                if (employee != null)
                {
                    if (!string.IsNullOrEmpty(employee.Image))
                        return $"/Images/Employee/Photo/{employee.Image}";
                    
                    if (employee.GenderId == 2)
                        return "/Images/Employee/femaleEmployee.png";
                }
            }
        }
        catch { }
        
        return "/Images/Employee/maleEmployee.png";
    }

    private string GetUserGender(ApplicationUser user)
    {
        if (user == null) return "male";
        
        try
        {
            if (user.UserType == 's')
            {
                // Students may not have gender, default to male
                return "male";
            }
            else if (user.UserType == 'e')
            {
                var employee = _employeeManager.GetByIdAsync(user.ReferenceId).Result;
                if (employee != null && employee.GenderId == 2)
                    return "female";
            }
        }
        catch { }
        
        return "male";
    }

    [Authorize(Roles = "SuperAdmin")]
    [Authorize(Policy = "DeleteUserAccountsPolicy")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        ApplicationUser user = await _userManager.FindByIdAsync(id);
        if (user != null)
        {
            return View(user);
        }
        TempData["msg"] = "User Not Found";
        return RedirectToAction("UserList");
    }

    [HttpPost]
    [ActionName("DeleteUser")]
    [Authorize(Roles = "SuperAdmin")]

    [Authorize(Policy = "DeleteUserAccountsPolicy")]
    public async Task<IActionResult> ConfirmDelete(string id, ApplicationUser model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }
        ApplicationUser user = await _userManager.FindByIdAsync(model.Id);
        if (user != null)
        {
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["msg"] = "User is Deleted";
                return RedirectToAction("UserList");
            }
            return View(user);
        }
        TempData["msg"] = "User Not Found";
        return RedirectToAction("UserList");
    }

    public IActionResult Confirmation(string userId)
    {
        return View();
    }

    [HttpPost]
    public IActionResult Confirmation()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [SignInEndpoint]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordVM model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var username = string.Empty;
        Student student = null;
        await _appLogger.WarningAsync($"{model.Email} user trying to reset password.");

        // The identifier may be an email/username or a numeric class roll. Parse
        // defensively: a plain (non-email, non-numeric) value is treated as a
        // username so this never throws on unexpected input.
        bool isEmail = IsValidEmail(model.Email);
        if (isEmail)
        {
            username = model.Email;
        }
        else if (int.TryParse(model.Email?.Trim(), out var classRoll))
        {
            student = await _studentManager.GetStudentByClassRollAsync(classRoll);
            if (student != null)
            {
                username = student.UniqueId;
            }
        }
        else
        {
            username = model.Email?.Trim();
        }

        var user = string.IsNullOrEmpty(username) ? null : await _userManager.FindByNameAsync(username);

        if (user == null)
        {
            ViewBag.msg = "Please enter a valid username, email or class roll.";
            return View(model);
        }

        // Best-effort display name; a missing employee/student record must not
        // break the reset.
        if (user.UserType == 'e')
        {
            var emp = await _employeeManager.GetByIdAsync(user.ReferenceId);
            model.Name = emp?.EmployeeName;
        }
        else if (user.UserType == 's')
        {
            student ??= await _studentManager.GetStudentByUniqueIdAsync(user.ReferenceId.ToString());
            model.Name = student?.Name;
        }

        // The one-time code is delivered to the phone/email already on file, so
        // email confirmation is NOT required. Validate the chosen channel has a
        // destination and give the user a clear message either way.
        bool wantsSms = string.Equals(model.VerificationBy, "SMS", StringComparison.OrdinalIgnoreCase);
        bool wantsApp = string.Equals(model.VerificationBy, "App", StringComparison.OrdinalIgnoreCase);
        HttpContext.Session.Remove("otpAttempts");
        HttpContext.Session.Remove("otpUserId");
        HttpContext.Session.Remove("otpMode");

        // Authenticator app: no message is sent; the code the app shows is checked on the next page.
        if (wantsApp)
        {
            var twoFactor = await _twoFactorSettings.GetAsync();
            if (!SMS.BLL.Managers.TwoFactor.TwoFactorRules.AppResetAllowed(twoFactor, user.TwoFactorEnabled))
            {
                ViewBag.msg = SMS.BLL.Managers.TwoFactor.TwoFactorRules.IsOn(twoFactor) && twoFactor.AllowPasswordReset
                    ? "This account has no authenticator app set up. Try SMS or Email."
                    : "Password reset with the authenticator app is not available. Try SMS or Email.";
                return View(model);
            }
            var appToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            HttpContext.Session.SetString("token", appToken);
            HttpContext.Session.SetString("useremail", model.Email);
            HttpContext.Session.SetString("otpUserId", user.Id);
            HttpContext.Session.SetString("otpMode", "app");
            HttpContext.Session.Remove("randomNumber");
            await _appLogger.WarningAsync($"{model.Email} user is resetting the password with the authenticator app.");
            TempData["OtpChannel"] = "App";
            return RedirectToAction("OTPGenerate");
        }

        if (wantsSms && string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            ViewBag.msg = "No phone number is on file for this account. Try Email instead.";
            return View(model);
        }
        if (!wantsSms && string.IsNullOrWhiteSpace(user.Email))
        {
            ViewBag.msg = "No email address is on file for this account. Try SMS instead.";
            return View(model);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var passwordResetLink = Url.Action("ResetPassword", "Accounts", new { email = model.Email, token = token }, Request.Scheme);

        HttpContext.Session.SetString("token", token);
        HttpContext.Session.SetString("passwordResetLink", passwordResetLink);
        HttpContext.Session.SetString("useremail", model.Email);

        Random rnd = new Random();
        int randomNumber = rnd.Next(100000, 999999);
        HttpContext.Session.SetString("randomNumber", randomNumber.ToString());
        var instituteInfo = await _instituteManager.GetAllAsync();
        string instituteName = instituteInfo.FirstOrDefault()?.Name;
        string text = "You are trying to reset your password. Your OTP is:" + randomNumber + " -" + instituteName;

        // The code itself is never logged (anyone who can read the logs could reset the password).
        await _appLogger.WarningAsync($"{model.Email} user was sent a password-reset code.");
        if (wantsSms)
        {
            await _appLogger.InfoAsync($"Before SMS Send; user = {model.Email}; phone number = {user.PhoneNumber}");
            bool smsSend = await MobileSMS.SendSMS(user.PhoneNumber, text);
            if (!smsSend)
            {
                ViewBag.msg = "SMS not sent due to technical problem, Try again.";
                return View(model);
            }

            // Logging the OTP SMS must never break the reset flow.
            try
            {
                await _phoneSMSManager.AddAsync(new PhoneSMS
                {
                    Text = text,
                    CreatedAt = DateTime.Now,
                    CreatedBy = model.Email,
                    MobileNumber = user.PhoneNumber,
                    MACAddress = MACService.GetMAC(),
                    SMSType = "OTP"
                });
            }
            catch (Exception ex)
            {
                await _appLogger.WarningAsync($"Could not record OTP SMS for {model.Email}: {ex.Message}");
            }

            TempData["OtpChannel"] = "SMS";
            return RedirectToAction("OTPGenerate");
        }
        else
        {
            // Send to the address on file, not model.Email — the user may have
            // entered a class roll rather than an email.
            bool isSend = EmailService.SendOTP(user.Email, "One time password", DateTime.Now, randomNumber.ToString());
            if (!isSend)
            {
                ViewBag.msg = "Email not sent due to technical problem, Try again.";
                return View(model);
            }

            TempData["OtpChannel"] = "Email";
            return RedirectToAction("OTPGenerate");
        }
    }

    [HttpGet, AllowAnonymous]
    public IActionResult OTPGenerate()
    {
        return View();
    }

    [HttpPost, AllowAnonymous]
    [SignInEndpoint]
    public async Task<IActionResult> OTPGenerate(OTPVM model)
    {
        
        var email = HttpContext.Session.GetString("useremail");
        model.Email = email;
        if (ModelState.IsValid)
        {
            var token = HttpContext.Session.GetString("token");

            // A few tries per code, then the reset starts again (a 6-digit code must not be guessable).
            var attempts = HttpContext.Session.GetInt32("otpAttempts") ?? 0;
            if (attempts >= SMS.BLL.Managers.TwoFactor.TwoFactorRules.MaxResetCodeAttempts)
            {
                ClearResetSession();
                TempData["msg"] = "Too many wrong codes. Please start again.";
                return RedirectToAction("ForgotPassword");
            }

            bool matched;
            if (HttpContext.Session.GetString("otpMode") == "app")
            {
                var resetUser = await _userManager.FindByIdAsync(HttpContext.Session.GetString("otpUserId") ?? string.Empty);
                matched = resetUser != null && resetUser.TwoFactorEnabled
                          && SMS.BLL.Managers.TwoFactor.TwoFactorRules.AppResetAllowed(await _twoFactorSettings.GetAsync(), true)
                          && await _userManager.VerifyTwoFactorTokenAsync(resetUser,
                              _userManager.Options.Tokens.AuthenticatorTokenProvider, model.OTP.ToString("D6"));
            }
            else
            {
                var expected = HttpContext.Session.GetString("randomNumber");
                matched = !string.IsNullOrEmpty(expected) && model.OTP.ToString() == expected;
            }

            if (matched)
            {
                ResetPasswordVM resetPasswordVM = new ResetPasswordVM();
                resetPasswordVM.Email = model.Email;
                resetPasswordVM.Token = token;
                ClearResetSession();
                return View("ResetPassword", resetPasswordVM);
            }
            else
            {
                HttpContext.Session.SetInt32("otpAttempts", attempts + 1);
                ViewBag.msg = "OTP is not matched";
                return View(model);
            }
        }
        return RedirectToAction("ForgotPassword");
    }

    private void ClearResetSession()
    {
        foreach (var key in new[] { "randomNumber", "token", "useremail", "otpAttempts", "otpUserId", "otpMode" })
        {
            HttpContext.Session.Remove(key);
        }
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword()
    {
        return View();
    }

    [HttpPost, AllowAnonymous]
    [SignInEndpoint]
    public async Task<IActionResult> ResetPassword(ResetPasswordVM model)
    {
        if (ModelState.IsValid)
        {
            bool isValieUser = IsValidEmail(model.Email);
            ApplicationUser user = null;
            if (isValieUser)
            {
                user = await _userManager.FindByEmailAsync(model.Email);
            }
            else if (int.TryParse(model.Email?.Trim(), out var classRoll))
            {
                var student = await _studentManager.GetStudentByClassRollAsync(classRoll);
                if (student != null)
                {
                    user = await _userManager.FindByNameAsync(student.UniqueId);
                }
            }
            else
            {
                user = await _userManager.FindByNameAsync(model.Email?.Trim());
            }
            
            if (user != null)
            {
                var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
                if (result.Succeeded)
                {
                    await _appLogger.InfoAsync($"Password reset to {SMS_App.Utilities.LoggerService.SensitiveLogText.Secret(model.Password)} by {model.Email}", "Password Reset Success");
                    return View("ResetPasswordConfirmation");
                }
                ViewBag.msg = "Password not changed. Please input proper password";
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            else
            {
                await _appLogger.WarningAsync($"Password reset attempt failed. User with email {model.Email} not found.");
                TempData["msg"] = "User doesn't found";
                return RedirectToAction("ForgotPassword");
            }
        }
        return View(model);
    }

    [Authorize(Roles = "SuperAdmin")]
    [Authorize(Policy = "ViewRolesAccountsPolicy")]
    public async Task<IActionResult> RoleList()
    {
        List<RoleListWIthUserVM> roleListWIthUserVMs = new List<RoleListWIthUserVM>();
        var allUser = _userManager.Users.Where(s => s.UserType == 'e');
        var roleList = _roleManager.Roles;
        foreach (var role in roleList)
        {
            RoleListWIthUserVM roleListWIthUserVM = new RoleListWIthUserVM();
            roleListWIthUserVM.IdentityRole = role;
            var selectedUer = new List<ApplicationUser>();
            foreach (var user in allUser)
            {
                if (await _userManager.IsInRoleAsync(user, role.Name))
                {
                    selectedUer.Add(user);
                }
            }
            roleListWIthUserVM.Users = selectedUer;
            roleListWIthUserVMs.Add(roleListWIthUserVM);
        }
        return View(roleListWIthUserVMs);
    }

    [HttpGet]
    public IActionResult CreateRole()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Policy = "CreateRoleAccountsPolicy")]
    public async Task<IActionResult> CreateRole(CreateRoleVM model)
    {
        if (ModelState.IsValid)
        {
            IdentityRole identityRole = new IdentityRole
            {
                Name = model.RoleName
            };
            IdentityResult result = await _roleManager.CreateAsync(identityRole);
            if (result.Succeeded)
            {
                return RedirectToAction("RoleList");
            }
        }
        return View();
    }

    [HttpGet]
    [Authorize(Policy = "EditRoleAccountsPolicy")]
    public async Task<IActionResult> EditRole(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role == null)
        {
            ViewBag.ErrorMessage = $"Role with Id = {id} cannot be found";
            return View("Not Found");
        }
        EditRoleVM editRoleVM = new()
        {
            Id = role.Id,
            RoleName = role.Name,
            ApplicationUsers = new List<string>()
        };

        //Retrive all the users
        foreach (var user in _userManager.Users)
        {
            if (await _userManager.IsInRoleAsync(user, role.Name))
            {
                editRoleVM.ApplicationUsers.Add(user.UserName);
            }
        }

        return View(editRoleVM);
    }

    [Authorize(Policy = "EditRoleAccountsPolicy")]
    public async Task<IActionResult> EditRole(EditRoleVM model)
    {
        IdentityRole role = await _roleManager.FindByIdAsync(model.Id);
        if (role == null)
        {
            ViewBag.ErrorMessage = $"Role with Id={model.Id} cannot be found.";
            return View("Not Found");
        }
        role.Name = model.RoleName;
        var result = await _roleManager.UpdateAsync(role);
        if (result.Succeeded)
        {
            return RedirectToAction("EditRole", new { id = model.Id });
        }
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }
        return View(model);
    }

    [HttpGet]
    [Authorize(Policy = "AddOrRemoveUserAccountsPolicy")]
    public async Task<IActionResult> AddOrRemoveUser(string id)
    {
        var existRole = await _roleManager.FindByIdAsync(id);
        if (existRole == null)
        {
            ViewBag.ErrorMessage = $"Role with Id ={id} cannot be found";
            return View("Not Found");
        }
        ViewBag.RoleId = id;
        ViewBag.RoleName = existRole.Name;
        var model = new List<UserRoleVM>();
        foreach (var user in _userManager.Users.Where(u => u.UserType == 'e'))
        {
            var userRoleVm = new UserRoleVM
            {
                UserId = user.Id,
                UserName = user.UserName,
                UserType = user.UserType
            };
            if (await _userManager.IsInRoleAsync(user, existRole.Name))
            {
                userRoleVm.IsSelected = true;
            }
            else
            {
                userRoleVm.IsSelected = false;
            }
            model.Add(userRoleVm);
        }
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = "AddOrRemoveUserAccountsPolicy")]
    public async Task<IActionResult> AddOrRemoveUser(List<UserRoleVM> model, string roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        if (role == null)
        {
            ViewBag.ErrorMessage = $"Role with Id ={roleId} cannot be found";
            return View("Not Found");
        }

        for (int i = 0; i < model.Count; i++)
        {
            var user = await _userManager.FindByIdAsync(model[i].UserId);
            IdentityResult result = null;
            if (model[i].IsSelected && !(await _userManager.IsInRoleAsync(user, role.Name)))
            {
                result = await _userManager.AddToRoleAsync(user, role.Name);
            }
            else if (!model[i].IsSelected && (await _userManager.IsInRoleAsync(user, role.Name)))
            {
                result = await _userManager.RemoveFromRoleAsync(user, role.Name);
            }
            else
            {
                continue;
            }
            if (result.Succeeded)
            {
                // Role membership feeds the request principal via
                // PermissionClaimsTransformation: drop the cached set so the
                // change applies on the user's next request, no re-login.
                _cache.Remove(PermissionClaimsTransformation.CacheKey(_tenant,
                    user.Id, await _userManager.GetSecurityStampAsync(user)));
                if (i < (model.Count - 1))
                {
                    continue;
                }
            }
        }
        return RedirectToAction("EditRole", new { id = roleId });
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [AllowAnonymous]
    public async Task<JsonResult> GetUserByUserType(char id)
    {
        if (id == 'e')
        {
            var empList = await _employeeManager.GetAllAsync();
            var eList = from e in empList
                        select new { userType = 'e', name = e.EmployeeName, value = e.Id, image = e.Image, phone = e.Phone };
            return Json(eList);
        }
        else
        {
            var stuList = from s in await _studentManager.GetAllAsync()
                            select new { userType = 's', name = s.Name, value = s.Id, image = s.Photo, roll = s.ClassRoll, phone = s.PhoneNo };


            return Json(stuList);
        }
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<JsonResult> GetUserById(int id, string type)
    {

        if (type == "e")
        {
            Employee employee = await _employeeManager.GetByIdAsync(id);
            return Json(new { email = employee.Email, phone = employee.Phone });
        }
        else if (type == "s")
        {
            Student student = await _studentManager.GetByIdAsync(id);
            return Json(new { email = student.Email, phone = student.PhoneNo });
        }
        return Json("");
    }

    [AllowAnonymous]
    public async Task<JsonResult> GetUserByEmail(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        string phoneNumber = "";
        if (user.UserType == 'e')
        {
            var emp = await _employeeManager.GetByIdAsync(user.ReferenceId);
            phoneNumber = emp.Phone;
        }
        if (user.UserType == 's')
        {
            var std = await _studentManager.GetByIdAsync(user.ReferenceId);
            phoneNumber = std.PhoneNo;
        }
        if (user != null && await _userManager.IsEmailConfirmedAsync(user))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResetLink = Url.Action("ResetPassword", "Accounts", new { email = email, token = token }, Request.Scheme);
            return Json(new { token = token, link = passwordResetLink, phone = phoneNumber });
        }
        return Json("");
    }

    public bool IsValidEmail(string email)
    {
        try
        {
            var mailAddress = new MailAddress(email);
            return mailAddress.Address == email;
        }
        catch
        {
            return false;
        }
    }
}

