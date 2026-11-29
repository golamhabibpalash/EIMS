using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SMS_App.Localization;

/// <summary>
/// The languages a user can pick for the screen text (English, Bangla).
///
/// Only the UI culture changes. The formatting culture (dates, numbers, decimal separators,
/// model binding of posted values) stays the server's own culture for every language, exactly
/// as before localization existed, so switching to Bangla can never change how a date is
/// parsed or how an amount is stored.
/// </summary>
public static class AppLanguages
{
    public const string English = "en";
    public const string Bangla = "bn";

    /// <summary>Cookie holding the chosen language; per host, so per school.</summary>
    public const string CookieName = ".SchoolBD.Language";

    public static readonly IReadOnlyList<(string Code, string NativeName)> All = new[]
    {
        (English, "English"),
        (Bangla, "বাংলা"),
    };

    public static bool IsSupported(string code) =>
        !string.IsNullOrWhiteSpace(code) && All.Any(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));

    /// <summary>True when the current request's screen language is Bangla.</summary>
    public static bool IsBangla => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == Bangla;

    /// <summary>Two-letter code of the current screen language, for &lt;html lang&gt;.</summary>
    public static string Current => IsBangla ? Bangla : English;

    /// <param name="formatCulture">The culture the app formatted with before localization (the server's).</param>
    public static RequestLocalizationOptions BuildOptions(CultureInfo formatCulture)
    {
        var options = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(formatCulture, new CultureInfo(English)),
            SupportedCultures = new List<CultureInfo> { formatCulture },
            SupportedUICultures = All.Select(l => new CultureInfo(l.Code)).ToList(),
            FallBackToParentUICultures = true,
        };
        // Only an explicit choice switches the language: no query string, no Accept-Language,
        // so existing users keep seeing English until they pick Bangla themselves.
        options.RequestCultureProviders = new List<IRequestCultureProvider>
        {
            new CookieRequestCultureProvider { CookieName = CookieName }
        };
        return options;
    }

    /// <summary>Cookie value for a language; the formatting culture is left to the default.</summary>
    public static string CookieValue(string code) =>
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(code, code));

    public static CookieOptions CookieOptions(bool secure) => new()
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1),
        IsEssential = true,
        HttpOnly = true,
        Secure = secure,
        SameSite = SameSiteMode.Lax,
        Path = "/",
    };
}

/// <summary>View helpers for the shared string table.</summary>
public static class LocalizerExtensions
{
    /// <summary>Translates text that may be null or empty (menu labels, page titles); empty stays empty.</summary>
    public static string T(this Microsoft.Extensions.Localization.IStringLocalizer localizer, string text) =>
        string.IsNullOrWhiteSpace(text) ? text ?? string.Empty : localizer[text].Value;
}
