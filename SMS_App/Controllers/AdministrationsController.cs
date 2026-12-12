//using IdentityServer4.EntityFramework.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SchoolManagementSystem;
using SMS_App.Configurations;
using SMS_App.Utilities.Administration;
using SMS_App.ViewModels.AdministrationVM;
using SMS_App.ViewModels.ClaimContext;
using SMS.BLL.Contracts;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SMS_App.Controllers
{
    [Authorize(Roles = "SuperAdmin, Admin")]
    public class AdministrationsController : Controller
    {
        private readonly IEmployeeManager _employeeManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IClaimStoreManager _claimStoreManager;
        private readonly IProjectModuleManager _projectModuleManager;
        private readonly IMemoryCache _cache;
        private readonly SMS.BLL.MultiTenancy.ITenantContext _tenant;
        public AdministrationsController(IEmployeeManager employeeManager, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, IClaimStoreManager claimStoreManager, IProjectModuleManager projectModuleManager, IMemoryCache cache, SMS.BLL.MultiTenancy.ITenantContext tenant)
        {
            _employeeManager = employeeManager;
            _userManager = userManager;
            _roleManager = roleManager;
            _claimStoreManager = claimStoreManager;
            _projectModuleManager = projectModuleManager;
            _cache = cache;
            _tenant = tenant;
        }

        [Authorize(Policy = "ViewUserProfileAdministrationsPolicy")]
        public async Task<IActionResult> UserProfile(string userId)
        {
            GlobalUI.PageTitle = "User Profile";
            UserProfileVM userProfileVM = new UserProfileVM();
            var allUser = _userManager.Users.Where(s => s.UserType == 'e').OrderBy(s => s.UserName);
            ViewBag.UserList = userProfileVM.UserList = new SelectList(allUser, "Id", "UserName");

            UserRoleClaimsVM userRoleClaimsVM = new UserRoleClaimsVM();
            List<ProjectModule> modules = (List<ProjectModule>)await _projectModuleManager.GetAllAsync();
            if (userId != null)
            {
                ApplicationUser aUser = await _userManager.FindByIdAsync(userId);
                if (aUser != null)
                {
                    ViewBag.UserName = aUser.UserName;
                    var userIsInRole = await _userManager.GetRolesAsync(aUser);
                    var userInClaims = await _userManager.GetClaimsAsync(aUser);

                    // Only employee accounts point ReferenceId at an Employee; others show account details only.
                    userProfileVM.Employee = aUser.UserType == 'e' && aUser.ReferenceId > 0
                        ? await _employeeManager.GetByIdAsync(aUser.ReferenceId)
                        : null;
                    //userRoleClaimsVM.ApplicationRoles = new List<SelectListItem>();
                    var allRoles = await _roleManager.Roles.ToListAsync();
                    userRoleClaimsVM.ApplicationRoles = allRoles.Select(x => new SelectListItem()
                    {
                        Text = x.Name,
                        Value = x.Id,
                        Selected = userIsInRole.Any(s => s.Contains(x.Name))
                    }).ToList();

                    userRoleClaimsVM.ApplicationUser = aUser;
                    var claimStore = await _claimStoreManager.GetAllAsync();
                    userRoleClaimsVM.ApplicationClaims = claimStore.Select(s => new SelectListItem
                    {
                        Text = s.ClaimType,
                        Value = s.ClaimValue,
                        Selected = userInClaims.Any(c => c.Value == s.ClaimValue)
                    }).ToList();

                    userProfileVM.UserRoleClaimsVM = userRoleClaimsVM;
                    userProfileVM.ClaimStore = (List<ClaimStores>)claimStore;
                    userProfileVM.Account = await BuildAccountSummaryAsync(aUser, userInClaims, userIsInRole, modules, claimStore);
                }
            }
            userProfileVM.Modules = modules;

            ViewData["EmployeeList"] = new SelectList(await _employeeManager.GetAllAsync(), "Id", "Name");
            return View(userProfileVM);
        }
        
        [HttpPost]
        [Authorize(Policy = "EditUserProfileAdministrationsPolicy")]   
        public async Task<IActionResult> UserProfile(UserProfileVM model)
        {
            GlobalUI.PageTitle = "User Profile";

            var allUsers = await _userManager.Users
                .Where(u => u.UserType == 'e')
                .ToListAsync();

            var userId = model.UserRoleClaimsVM.ApplicationUser.Id;
            var aUser = await _userManager.FindByIdAsync(userId);
            if (aUser == null)
            {
                TempData["failed"] = "User not found.";
                return RedirectToAction(nameof(UserProfile));
            }

            ViewBag.UserList = model.UserList = new SelectList(allUsers, "Id", "UserName", aUser.Id);
            ViewBag.UserName = aUser.UserName;

            try
            {
                // Claims
                var claimStore = await _claimStoreManager.GetAllAsync();
                var allClaims = claimStore.Select(c => new Claim(c.ClaimType, c.ClaimValue)).ToList();

                var selectedValues = model.UserRoleClaimsVM.ApplicationClaims
                    .Where(x => x.Selected)
                    .Select(x => x.Value)
                    .ToHashSet();

                var selectedClaims = allClaims
                    .Where(c => selectedValues.Contains(c.Value))
                    .ToList();

                var existingClaims = await _userManager.GetClaimsAsync(aUser);

                // Claims to remove
                var toRemove = existingClaims
                    .Where(ec => !selectedValues.Contains(ec.Value))
                    .ToList();

                // Claims to add
                var toAdd = selectedClaims
                    .Where(sc => !existingClaims.Any(ec => ec.Value == sc.Value))
                    .ToList();

                foreach (var claim in toRemove)
                    await _userManager.RemoveClaimAsync(aUser, claim);

                foreach (var claim in toAdd)
                    await _userManager.AddClaimAsync(aUser, claim);

                // Auto-sync: drop the cached permission set so the user's next
                // request reloads fresh claims - no logout/login needed. This also
                // makes revocations effective immediately (safer than waiting for
                // cookie/cache expiry).
                _cache.Remove(PermissionClaimsTransformation.CacheKey(_tenant,
                    aUser.Id, await _userManager.GetSecurityStampAsync(aUser)));

                // Roles
                var userRoles = await _userManager.GetRolesAsync(aUser);

                model.UserRoleClaimsVM.ApplicationRoles = await _roleManager.Roles
                    .Select(role => new SelectListItem
                    {
                        Text = role.Name,
                        Value = role.Id,
                        Selected = userRoles.Contains(role.Name)
                    }).ToListAsync();

                var userClaims = await _userManager.GetClaimsAsync(aUser);
                model.UserRoleClaimsVM.ApplicationClaims = claimStore
                    .Select(c => new SelectListItem
                    {
                        Text = c.ClaimType,
                        Value = c.ClaimValue,
                        Selected = userClaims.Any(uc => uc.Value == c.ClaimValue)
                    }).ToList();

                // Employee info
                model.Employee = aUser.UserType == 'e' && aUser.ReferenceId > 0
                    ? await _employeeManager.GetByIdAsync(aUser.ReferenceId)
                    : null;

                // Modules
                model.Modules = (List<ProjectModule>)await _projectModuleManager.GetAllAsync();
                model.Account = await BuildAccountSummaryAsync(aUser, userClaims, userRoles, model.Modules, claimStore);

                model.UserRoleClaimsVM.ApplicationUser = aUser;
                TempData["created"] = "User Profile updated";
            }
            catch (Exception)
            {
                TempData["failed"] = "Exception! User Profile Update Failed";
            }

            return View(model);
        }

        /// <summary>
        /// Loads what the Profile tab needs (the claims of every role the user is in) and hands it to
        /// <see cref="UserAccountSummaryBuilder"/>.
        /// </summary>
        private async Task<UserAccountSummaryVM> BuildAccountSummaryAsync(
            ApplicationUser user,
            IEnumerable<Claim> userClaims,
            IEnumerable<string> roleNames,
            IEnumerable<ProjectModule> modules,
            IEnumerable<ClaimStores> claimStore)
        {
            var roleClaims = new Dictionary<string, IList<Claim>>();
            foreach (var roleName in roleNames)
            {
                var role = await _roleManager.FindByNameAsync(roleName);
                roleClaims[roleName] = role == null ? new List<Claim>() : await _roleManager.GetClaimsAsync(role);
            }

            return UserAccountSummaryBuilder.Build(user, userClaims, roleClaims, modules, claimStore);
        }
    }
}
