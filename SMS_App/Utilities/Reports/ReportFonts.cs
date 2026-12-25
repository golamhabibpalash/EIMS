using System.Threading;
using QuestPDF.Drawing;

namespace SMS_App.Utilities.Reports;

/// <summary>
/// Fonts the PDF reports need beyond QuestPDF's built-in Lato. Noto Sans Bengali (SIL Open Font
/// License, Resources/Fonts/NotoSansBengali-OFL.txt) is embedded in the app so Bangla prints the
/// same on every server, whatever fonts the machine has.
/// </summary>
public static class ReportFonts
{
    public const string Bangla = "Noto Sans Bengali";
    public const string Latin = "Lato";

    private static int _registered;

    /// <summary>Registers the embedded fonts once per process (safe to call from anywhere, any number of times).</summary>
    public static void EnsureRegistered()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 1) return;
        var assembly = typeof(ReportFonts).Assembly;
        foreach (var weight in new[] { "Regular", "SemiBold", "Bold" })
        {
            using var stream = assembly.GetManifestResourceStream($"SMS_App.Fonts.NotoSansBengali-{weight}.ttf");
            if (stream != null) FontManager.RegisterFont(stream);
        }
    }
}
