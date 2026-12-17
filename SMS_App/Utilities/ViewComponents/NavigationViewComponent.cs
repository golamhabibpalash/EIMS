using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SMS_App.ViewModels.ModuleSubModuleVM;
using SMS.BLL.Contracts;
using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Utilities.ViewComponents;

public class NavigationViewComponent : ViewComponent
{
    private readonly SiteMap _siteMap;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IProjectModuleManager _projectModuleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SMS_App.Utilities.ClassTeachers.IClassTeacherAccess _classTeacherAccess;
    private readonly SMS_App.Utilities.Inventory.InventoryMenuClaims _inventoryMenuClaims;

    /// <summary>
    /// Not a permission: shown to anyone who is currently a class teacher, so "My Classes"
    /// appears (and disappears) with the assignment itself, with no role setup.
    /// </summary>
    public const string ClassTeacherMenuClaim = "ClassTeacherAccess";

    /// <summary>
    /// Not a permission either: the Attendance Settings page is super-admin only, so its menu item
    /// is shown only to users in the SuperAdmin role (the controller enforces the same).
    /// </summary>
    public const string AttendanceSettingsMenuClaim = "AttendanceSettingsAccess";

    /// <summary>
    /// Not a permission: "My Evaluations" is the voter screen, open to any signed-in student or
    /// employee. The page itself shows "nothing open for you" when the user is not an eligible voter
    /// in a currently-open period, so it is safe to surface the link to all authenticated users.
    /// </summary>
    public const string EvaluationVoterMenuClaim = "EvaluationVoterAccess";

    /// <summary>
    /// The "Fee Allocations" menu item asks for ViewStudentFeeAllocationsPolicy, but the page itself
    /// is guarded by IndexStudentFeeAllocationsPolicy, and newer schools (the PostgreSQL seed) grant
    /// only that value. Either value shows the item, so older schools keep it and newer ones get it.
    /// </summary>
    private static readonly (string Held, string MenuClaim)[] MenuClaimAliases =
    {
        ("IndexStudentFeeAllocationsPolicy", "ViewStudentFeeAllocationsPolicy"),
    };

    public NavigationViewComponent(
        SiteMap siteMap,
        IHttpContextAccessor httpContextAccessor,
        IProjectModuleManager projectModuleManager,
        UserManager<ApplicationUser> userManager,
        SMS_App.Utilities.ClassTeachers.IClassTeacherAccess classTeacherAccess,
        SMS_App.Utilities.Inventory.InventoryMenuClaims inventoryMenuClaims)
    {
        _inventoryMenuClaims = inventoryMenuClaims;
        _classTeacherAccess = classTeacherAccess;
        _siteMap = siteMap;
        _httpContextAccessor = httpContextAccessor;
        _projectModuleManager = projectModuleManager;
        _userManager = userManager;
    }

    // viewName selects the markup flavor: "Default" (admin Smart theme) or
    // "Gentelella" (teacher/student layouts). Filtering is identical - user
    // claims + active DB modules - so every layout is permission-driven from
    // the same SiteMap source with no per-layout hardcoding.
    public async Task<IViewComponentResult> InvokeAsync(string viewName = "Default")
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null)
            return View(new SiteMap { Modules = new List<Module>() });

        // Active module names only. GetAllAsync also loaded every sub-module and claim on
        // every page view, none of which is used here.
        var activeModuleNames = (await _projectModuleManager.FindAllAsync(m => m.Status))
            .Select(m => m.ModuleName)
            .ToHashSet();

        // Filter sitemap modules by active DB modules
        var activeModulesFromSiteMap = _siteMap.Modules
            .Where(m => activeModuleNames.Contains(m.SystemName))
            .ToList();

        // Collect user claims (values only)
        var userClaims = user.Claims
                            .Select(c => c.Value.Trim())
                            .ToList();
        if ((await _classTeacherAccess.GetMyAssignmentsAsync(user)).Count > 0)
            userClaims.Add(ClassTeacherMenuClaim);
        if (user.IsInRole("SuperAdmin"))
            userClaims.Add(AttendanceSettingsMenuClaim);
        foreach (var (held, menuClaim) in MenuClaimAliases)
            if (userClaims.Contains(held))
                userClaims.Add(menuClaim);
        if (activeModuleNames.Contains("Inventory"))
            userClaims.AddRange(await _inventoryMenuClaims.GetAsync(userClaims));
        // Voter screen: visible to any authenticated user; the page handles the not-a-voter case.
        userClaims.Add(EvaluationVoterMenuClaim);

        // Get current route for active highlighting
        var routeData = _httpContextAccessor.HttpContext?.GetRouteData();
        var currentController = routeData?.Values["controller"]?.ToString();
        var currentAction = routeData?.Values["action"]?.ToString();

        ViewData["CurrentController"] = currentController;
        ViewData["CurrentAction"] = currentAction;

        // Filter modules → submodules → items
        var filteredModules = activeModulesFromSiteMap
            .Select(m => new Module
            {
                SystemName = m.SystemName,
                DisplayName = m.DisplayName,
                Icon = m.Icon,
                Permission = m.Permission,
                Submodules = m.Submodules.Select(s => new Submodule
                {
                    SystemName = s.SystemName,
                    DisplayName = s.DisplayName,
                    Icon = s.Icon,
                    Items = s.Items
                    .Where(i => userClaims.Contains(i.Claim?.Trim()))
                    .Select(i => new Item
                    {
                        SystemName = i.SystemName,
                        DisplayName = i.DisplayName,
                        Controller = i.Controller,
                        Action = i.Action,
                        Claim = i.Claim
                    })
                    .ToList()
                }).ToList()
            })
            .ToList();

        var filteredSiteMap = new SiteMap { Modules = filteredModules };

        return View(viewName, filteredSiteMap);
    }
}
