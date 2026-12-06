using SMS.Entities.Utilities;
using Xunit;

namespace SMS.Tests.Attendance
{
    public class SessionYearTests
    {
        [Theory]
        // The bug: a "2026-2027" session running in 2026 must resolve to 2026, not 2027,
        // so the punch-year filter and the day window use the year attendance is actually in.
        [InlineData("2026-2027", 2026, 2026)]
        [InlineData("2026-2027", 2027, 2027)]
        // No regression for the common "start-end" form whose end year matches "now".
        [InlineData("2025-2026", 2026, 2026)]
        [InlineData("2025-2026", 2025, 2025)]
        // Single-year names resolve to that year whatever "now" is.
        [InlineData("2026", 2026, 2026)]
        [InlineData("2026", 2028, 2026)]
        // When "now" is in neither year, pick the nearest (tie -> later year).
        [InlineData("2024-2025", 2027, 2025)]
        [InlineData("2030-2031", 2026, 2030)]
        // Names with extra text still yield the right year.
        [InlineData("Session 2026-2027 (Annual)", 2026, 2026)]
        public void Resolve_picks_the_year_now_falls_in(string name, int currentYear, int expected)
        {
            Assert.Equal(expected, SessionYear.Resolve(name, currentYear));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("No year here")]
        public void Resolve_falls_back_to_current_year_when_no_year_in_name(string name)
        {
            Assert.Equal(2026, SessionYear.Resolve(name, 2026));
        }
    }
}
