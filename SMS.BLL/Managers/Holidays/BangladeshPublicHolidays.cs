using System;
using System.Collections.Generic;

namespace SMS.BLL.Managers.Holidays
{
    /// <summary>
    /// Starting list of Bangladesh public holidays for the year planner. Fixed-date holidays come
    /// with their date; moon-based ones (Eid, Shab-e-Barat, Puja...) move every year, so they come
    /// without a date and the school enters it. The government list changes from time to time -
    /// the planner asks staff to check it, and every row can be edited or left out.
    /// </summary>
    public static class BangladeshPublicHolidays
    {
        public sealed record Preset(string Name, string NameBangla, int? Month, int? Day, int Days);

        public static readonly IReadOnlyList<Preset> All = new[]
        {
            new Preset("Shaheed Day and International Mother Language Day", "শহীদ দিবস ও আন্তর্জাতিক মাতৃভাষা দিবস", 2, 21, 1),
            new Preset("Shab-e-Barat", "শবে বরাত", null, null, 1),
            new Preset("Independence and National Day", "স্বাধীনতা ও জাতীয় দিবস", 3, 26, 1),
            new Preset("Shab-e-Qadr", "শবে কদর", null, null, 1),
            new Preset("Eid-ul-Fitr", "ঈদুল ফিতর", null, null, 3),
            new Preset("Bengali New Year (Pohela Boishakh)", "পহেলা বৈশাখ", 4, 14, 1),
            new Preset("May Day", "মে দিবস", 5, 1, 1),
            new Preset("Buddha Purnima", "বুদ্ধ পূর্ণিমা", null, null, 1),
            new Preset("Eid-ul-Azha", "ঈদুল আজহা", null, null, 3),
            new Preset("Ashura", "আশুরা", null, null, 1),
            new Preset("July Mass Uprising Day", "জুলাই গণঅভ্যুত্থান দিবস", 8, 5, 1),
            new Preset("Janmashtami", "জন্মাষ্টমী", null, null, 1),
            new Preset("Eid-e-Miladunnabi", "ঈদে মিলাদুন্নবী", null, null, 1),
            new Preset("Durga Puja (Bijoya Dashami)", "দুর্গাপূজা (বিজয়া দশমী)", null, null, 1),
            new Preset("Victory Day", "বিজয় দিবস", 12, 16, 1),
            new Preset("Christmas Day", "বড়দিন", 12, 25, 1),
        };

        /// <summary>The preset's date in <paramref name="year"/>, or null when it moves with the moon.</summary>
        public static DateTime? DateIn(Preset preset, int year) =>
            preset.Month.HasValue && preset.Day.HasValue ? new DateTime(year, preset.Month.Value, preset.Day.Value) : null;
    }
}
