using SMS.Entities;

namespace SMS_App.Localization;

/// <summary>
/// The institute name for the screen: the Bangla name for users who chose Bangla (when one is
/// entered on the Institute page), otherwise the English name. Only for what the user reads on
/// screen; SMS, printed reports and the mobile API keep the official <see cref="Institute.Name"/>.
/// </summary>
public static class InstituteDisplayName
{
    public static string For(Institute institute) => For(institute, AppLanguages.IsBangla);

    public static string For(Institute institute, bool bangla)
    {
        if (institute == null) return null;
        return bangla && !string.IsNullOrWhiteSpace(institute.NameBangla)
            ? institute.NameBangla.Trim()
            : institute.Name;
    }
}
