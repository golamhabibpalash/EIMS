using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SMS.Entities;
using SMS.Entities.RptModels;

namespace SMS_App.Utilities.Reports;

/// <summary>Paper the seat-plan cards are tiled onto before being cut apart.</summary>
public enum SeatPlanSheet
{
    Legal,
    A4,
}

/// <summary>
/// Renders small 2in-tall seat-plan cards tiled three-across onto a Legal or A4 sheet.
/// Card width is derived from the sheet so three cards fill the printable width.
/// Every card is bordered and the cards sit flush against one another so the border
/// lines form a continuous grid the user can cut along.
/// </summary>
public class SeatPlanPdfBuilder : IDocument
{
    // Card height is fixed at 2in; width = (sheet width - side margins) / Columns
    // (~2.67in on Legal, ~2.59in on A4). Three 3in cards (9in) would not fit either sheet.
    private const float CardHeightInches = 2f;
    private const int Columns = 3;
    private const float SideMarginInches = 0.25f;

    private const float LegalWidthInches = 8.5f;
    private const float LegalHeightInches = 14f;
    private const float A4WidthInches = 8.26772f;   // 210mm
    private const float A4HeightInches = 11.69291f; // 297mm

    private const float InstituteFont = 11f;
    private const float ExamFont = 8f;
    private const float BannerFont = 11f;   // "SEAT PLAN" on the black banner
    private const float RollLabelFont = 8f; // "ROLL NO."
    private const float RollFont = 22f;     // the large roll number
    private const float NameFont = 11f;
    private const float ClassFont = 8.5f;

    private readonly Institute _institute;
    private readonly List<RptAdmitCardVM> _data;
    private readonly SeatPlanSheet _sheet;
    private readonly AdmitCardText _text;
    private readonly IReadOnlyDictionary<int, StudentBanglaNames> _banglaNames;

    private static string ToTitle(string s) =>
        string.IsNullOrWhiteSpace(s) ? ""
            : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());

    public SeatPlanPdfBuilder(Institute institute, List<RptAdmitCardVM> data,
        SeatPlanSheet sheet = SeatPlanSheet.Legal,
        AdmitCardLanguage language = AdmitCardLanguage.English,
        IReadOnlyDictionary<int, StudentBanglaNames> banglaNames = null)
    {
        ReportFonts.EnsureRegistered();
        _text = AdmitCardText.For(language);
        _banglaNames = banglaNames ?? new Dictionary<int, StudentBanglaNames>();
        _institute = institute;
        _data = data;
        _sheet = sheet;
    }

    private (float Width, float Height) SheetSpec => _sheet switch
    {
        SeatPlanSheet.A4 => (A4WidthInches, A4HeightInches),
        _ => (LegalWidthInches, LegalHeightInches),
    };

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        // One card per student (GetAdmitCard returns one row per subject).
        var students = _data
            .GroupBy(d => d.StudentId)
            .Select(g => g.First())
            .ToList();

        var spec = SheetSpec;

        // Split the printable width evenly across the columns.
        float horizontalMargin = SideMarginInches;
        float cardWidthInches = (spec.Width - 2 * SideMarginInches) / Columns;

        container.Page(page =>
        {
            page.Size(spec.Width, spec.Height, Unit.Inch);
            page.MarginVertical(0.25f, Unit.Inch);
            page.MarginHorizontal(horizontalMargin, Unit.Inch);
            // Bangla: Noto Sans Bengali first, Lato for Latin it lacks; English keeps Lato.
            page.DefaultTextStyle(x => (_text.IsBangla
                    ? x.FontFamily(ReportFonts.Bangla, ReportFonts.Latin)
                    : x.FontFamily(ReportFonts.Latin, ReportFonts.Bangla))
                .FontSize(ClassFont));

            page.Content().Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    for (int i = 0; i < Columns; i++)
                        c.ConstantColumn(cardWidthInches, Unit.Inch);
                });

                foreach (var student in students)
                {
                    table.Cell()
                        .Height(CardHeightInches, Unit.Inch)
                        // Specify the border colour explicitly: some QuestPDF versions default the
                        // border to a non-black/transparent colour, which renders the card grid
                        // invisible ("data shows but the boxes are gone") even though Border(1) is set.
                        .Border(1).BorderColor(Colors.Black)
                        .Element(c => ComposeCard(c, student));
                }
            });
        });
    }

    private void ComposeCard(IContainer container, RptAdmitCardVM student)
    {
        // Roll is displayed as 6 digits (the leading digit of the stored 7-digit
        // class roll is dropped), matching the Admit Card.
        var classRollDigits = student.ClassRoll.ToString("D7", CultureInfo.InvariantCulture);
        var rollDisplay = classRollDigits.Length > 6 ? classRollDigits[^6..] : classRollDigits;
        var classLine = _text.Class + _text.Value(student.ClassName) +
            (string.IsNullOrWhiteSpace(student.SectionName) ? "" : " - " + _text.Value(student.SectionName));
        _banglaNames.TryGetValue(student.StudentId, out var bn);
        // The Bangla card prints the institute's Bangla name when it has one.
        var instituteName = _text.IsBangla && !string.IsNullOrWhiteSpace(_institute?.NameBangla)
            ? _institute.NameBangla.Trim()
            : student.InstituteName ?? _institute?.Name ?? "";

        container.Padding(6).ScaleToFit().Column(card =>
        {
            card.Spacing(2);

            // Institute + exam, centred.
            card.Item().AlignCenter().Text(instituteName)
                .Bold().FontSize(InstituteFont);

            var examName = student.ExamGroupName ?? student.ExamTypeName ?? "";
            if (!string.IsNullOrWhiteSpace(examName))
                card.Item().AlignCenter().Text(examName).FontSize(ExamFont);

            // "SEAT PLAN" as a white-on-black banner spanning the card width.
            card.Item().PaddingTop(1).Background(Colors.Black).PaddingVertical(3)
                .AlignCenter().Text(_text.SeatPlan).FontColor(Colors.White).Bold().FontSize(BannerFont);

            // Roll number: small label over a large, bold, centred number.
            card.Item().PaddingTop(1).AlignCenter().Text(_text.RollNo).FontSize(RollLabelFont);
            card.Item().AlignCenter().Text(_text.Digits(rollDisplay)).Bold().FontSize(RollFont);

            // Student name (bold, centred) and class line.
            card.Item().AlignCenter().Text(_text.Name(ToTitle(student.StudentName), bn?.Name)).Bold().FontSize(NameFont);
            card.Item().AlignCenter().Text(classLine).FontSize(ClassFont);
        });
    }
}
