using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SMS_App.Localization;

namespace SMS_App.Controllers;

/// <summary>Switches the screen language (English / Bangla) for this browser.</summary>
[AllowAnonymous]
public class LanguageController : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Set(string culture, string returnUrl)
    {
        if (AppLanguages.IsSupported(culture))
        {
            Response.Cookies.Append(AppLanguages.CookieName,
                AppLanguages.CookieValue(culture.ToLowerInvariant()),
                AppLanguages.CookieOptions(Request.IsHttps));
        }

        // Only ever back to a page of this site.
        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
