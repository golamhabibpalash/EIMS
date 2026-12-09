using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SMS.Entities.Utilities
{
    /// <summary>
    /// Resolves the calendar year an academic session's attendance falls in.
    /// Session names are free text and may be a single year ("2026") or a range
    /// ("2026-2027"); attendance and the day window are calendar-year based, so the
    /// old "last 4 characters" rule picked 2027 for a "2026-2027" session that is
    /// actually running in 2026 - which filtered out every real punch and drove the
    /// day window negative. Prefer the year that "now" actually falls in.
    /// </summary>
    public static class SessionYear
    {
        /// <summary>
        /// Picks the four-digit year from <paramref name="sessionName"/> that the given
        /// <paramref name="currentYear"/> falls in. When the name offers no choice that
        /// matches, the year nearest to <paramref name="currentYear"/> is used (ties
        /// resolve to the later year); a name with no year at all falls back to
        /// <paramref name="currentYear"/>.
        /// </summary>
        public static int Resolve(string sessionName, int currentYear)
        {
            var years = ExtractYears(sessionName);
            if (years.Count == 0) return currentYear;
            if (years.Contains(currentYear)) return currentYear;

            return years
                .OrderBy(y => Math.Abs(y - currentYear))
                .ThenByDescending(y => y)
                .First();
        }

        private static List<int> ExtractYears(string sessionName)
        {
            var years = new List<int>();
            if (string.IsNullOrWhiteSpace(sessionName)) return years;

            foreach (Match m in Regex.Matches(sessionName, @"\d{4}"))
            {
                if (int.TryParse(m.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)
                    && !years.Contains(year))
                {
                    years.Add(year);
                }
            }
            return years;
        }
    }
}
