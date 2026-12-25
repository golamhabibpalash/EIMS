using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SMS_App.Utilities.Reports;

/// <summary>The language an admit card is printed in.</summary>
public enum AdmitCardLanguage
{
    English,
    Bangla
}

/// <summary>Bangla names of one student, printed on the Bangla admit card when they are filled in.</summary>
public sealed record StudentBanglaNames(string Name, string FatherName, string MotherName);

/// <summary>
/// The words printed on an admit card or seat plan, in English or Bangla. Labels and directions are fixed text;
/// values from the database (gender, religion, class, signature title) are put into Bangla when they
/// are a known word, otherwise printed as stored. Numbers use Bangla digits on the Bangla card.
/// </summary>
public sealed class AdmitCardText
{
    public static readonly AdmitCardText English = new(AdmitCardLanguage.English);
    public static readonly AdmitCardText Bangla = new(AdmitCardLanguage.Bangla);

    public static AdmitCardText For(AdmitCardLanguage language) => language == AdmitCardLanguage.Bangla ? Bangla : English;

    /// <summary>"bn" or "bangla" gives Bangla; anything else English (the default).</summary>
    public static AdmitCardLanguage Parse(string value) =>
        value != null && (value.Trim().Equals("bn", StringComparison.OrdinalIgnoreCase) || value.Trim().Equals("bangla", StringComparison.OrdinalIgnoreCase))
            ? AdmitCardLanguage.Bangla
            : AdmitCardLanguage.English;

    public AdmitCardLanguage Language { get; }
    public bool IsBangla => Language == AdmitCardLanguage.Bangla;

    private AdmitCardText(AdmitCardLanguage language) => Language = language;

    private string Pick(string english, string bangla) => IsBangla ? bangla : english;

    public string Title => Pick("ADMIT CARD", "প্রবেশপত্র");
    public string StudentName => Pick("Student Name: ", "শিক্ষার্থীর নাম: ");
    public string FatherName => Pick("Father's Name: ", "পিতার নাম: ");
    public string MotherName => Pick("Mother's Name: ", "মাতার নাম: ");
    public string Gender => Pick("Gender: ", "লিঙ্গ: ");
    public string Class => Pick("Class: ", "শ্রেণি: ");
    public string Roll => Pick("Roll: ", "রোল: ");
    public string RegistrationNo => Pick("Reg. No: ", "রেজি. নং: ");
    public string Religion => Pick("Religion: ", "ধর্ম: ");
    public string Subjects => Pick("Subjects:", "বিষয়সমূহ:");
    public string Direction => Pick("Direction:", "নির্দেশনা:");
    public string Eiin => Pick("EIIN: ", "ইআইআইএন: ");

    // Seat plan cards (SeatPlanPdfBuilder) share this wording.
    public string SeatPlan => Pick("SEAT PLAN", "আসন বিন্যাস");
    public string RollNo => Pick("ROLL NO.", "রোল নং");

    public string Direction1 => Pick(
        "1. The Examinee must bring the Admit Card in the Examination hall.",
        "১. পরীক্ষার্থীকে অবশ্যই প্রবেশপত্র সঙ্গে নিয়ে পরীক্ষার হলে আসতে হবে।");

    public string Direction2 => Pick(
        "2. The examinee must sign in the attendance sheet for each subject in the examination hall otherwise will be treated as absent in the respective subject(s).",
        "২. পরীক্ষার হলে প্রতিটি বিষয়ের হাজিরা খাতায় পরীক্ষার্থীকে স্বাক্ষর করতে হবে, অন্যথায় সংশ্লিষ্ট বিষয়ে অনুপস্থিত গণ্য হবে।");

    // Values stored in English in most schools. Matched case-insensitively after trimming; the
    // keys include spellings found in live data ("Cristian", "0ne").
    private static readonly Dictionary<string, string> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Male"] = "ছেলে", ["Female"] = "মেয়ে", ["Others"] = "অন্যান্য", ["Other"] = "অন্যান্য",
        ["Islam"] = "ইসলাম", ["Muslim"] = "ইসলাম", ["Hindu"] = "হিন্দু", ["Hinduism"] = "হিন্দু",
        ["Buddhist"] = "বৌদ্ধ", ["Buddhism"] = "বৌদ্ধ", ["Christian"] = "খ্রিস্টান", ["Cristian"] = "খ্রিস্টান", ["Christianity"] = "খ্রিস্টান",
        ["Play"] = "প্লে", ["Nursery"] = "নার্সারি", ["KG"] = "কেজি",
        ["One"] = "প্রথম", ["0ne"] = "প্রথম", ["Two"] = "দ্বিতীয়", ["Three"] = "তৃতীয়", ["Four"] = "চতুর্থ", ["Five"] = "পঞ্চম",
        ["Six"] = "ষষ্ঠ", ["Seven"] = "সপ্তম", ["Eight"] = "অষ্টম", ["Nine"] = "নবম", ["Ten"] = "দশম",
        ["Controller of Examinations"] = "পরীক্ষা নিয়ন্ত্রক", ["Controller of Examination"] = "পরীক্ষা নিয়ন্ত্রক",
        ["Head Teacher"] = "প্রধান শিক্ষক", ["Headmaster"] = "প্রধান শিক্ষক", ["Head Master"] = "প্রধান শিক্ষক",
        ["Principal"] = "অধ্যক্ষ", ["Vice Principal"] = "উপাধ্যক্ষ", ["Assistant Head Teacher"] = "সহকারী প্রধান শিক্ষক",
    };

    /// <summary>A stored value: in Bangla when it is a known word (Bangla card only), else as stored.</summary>
    public string Value(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value ?? "";
        if (!IsBangla) return value;
        return Words.TryGetValue(value.Trim(), out var bangla) ? bangla : Digits(value);
    }

    /// <summary>Western digits as Bangla digits on the Bangla card (roll, registration, session, subject code).</summary>
    public string Digits(string value)
    {
        if (!IsBangla || string.IsNullOrEmpty(value)) return value ?? "";
        var sb = new StringBuilder(value.Length);
        foreach (var ch in value) sb.Append(ch is >= '0' and <= '9' ? (char)('০' + (ch - '0')) : ch);
        return sb.ToString();
    }

    /// <summary>The Bangla name when the card is Bangla and one is filled in, otherwise the English one.</summary>
    public string Name(string english, string bangla) =>
        IsBangla && !string.IsNullOrWhiteSpace(bangla) ? bangla.Trim() : english;

    /// <summary>The institute name for the card.</summary>
    public string InstituteName(SMS.Entities.Institute institute) =>
        institute == null ? "" : Name(institute.Name ?? "", institute.NameBangla);
}
