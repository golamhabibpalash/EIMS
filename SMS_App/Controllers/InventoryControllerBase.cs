using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using SMS.BLL.Contracts;
using SMS.Entities.Inventory;
using SMS_App.Utilities.Institutes;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SMS_App.Controllers;

/// <summary>What the Inventory screens share: the manager, today's date, permission checks and translated messages.</summary>
[Authorize]
public abstract class InventoryControllerBase : Controller
{
    protected readonly IInventoryManager Inventory;
    protected readonly IAuthorizationService Authorization;
    protected readonly IStringLocalizer<SharedResource> L;

    protected InventoryControllerBase(IInventoryManager inventory, IAuthorizationService authorization, IStringLocalizer<SharedResource> localizer)
    {
        Inventory = inventory;
        Authorization = authorization;
        L = localizer;
    }

    protected string UserName => User?.Identity?.Name ?? "";

    /// <summary>Today in the institute's time zone (the Linux servers run on UTC).</summary>
    protected static DateTime Today => InstituteClock.Now().Date;

    protected async Task<bool> CanAsync(string policy) => (await Authorization.AuthorizeAsync(User, policy)).Succeeded;

    /// <summary>A manager message in the user's language, with its values filled in.</summary>
    protected string Text(string english, params object[] args)
    {
        var template = L[english ?? "Something went wrong."].Value;
        return args == null || args.Length == 0 ? template : string.Format(template, args);
    }

    protected string Text(InventoryResult result) => Text(result.Error, result.ErrorArgs);

    protected void Success(string english, params object[] args) => TempData["success"] = Text(english, args);

    /// <summary>Shows the outcome: the success message (plus the warning, when there is one) or the error.</summary>
    protected void Report(InventoryResult result, string successEnglish, params object[] args)
    {
        if (result.Ok)
        {
            Success(successEnglish, args);
            if (!string.IsNullOrEmpty(result.Warning)) TempData["warning"] = Text(result.Warning);
        }
        else
        {
            TempData["error"] = Text(result);
        }
    }

    /// <summary>The first model-binding / validation message, translated, or the fallback.</summary>
    protected string FirstError(string fallback) =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m))
        ?? Text(fallback);

    protected async Task<SelectList> StoreListAsync(int? selected, bool activeOnly = true)
    {
        var stores = (await Inventory.GetStoresAsync()).Where(s => !activeOnly || s.IsActive || s.Id == selected);
        return new SelectList(stores, "Id", "Name", selected);
    }
}
