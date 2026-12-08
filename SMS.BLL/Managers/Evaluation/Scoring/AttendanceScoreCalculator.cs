using System;

namespace SMS.BLL.Managers.Evaluation.Scoring
{
    /// <summary>
    /// Derives an attendance percentage and a normalised 0..10 attendance score from present/working
    /// days. EIMS records presence only (a punch = present), so only present/absent/percentage are
    /// available; late and approved-leave penalties are not modelled because the source data does not
    /// exist. All decimal, guards divide-by-zero.
    /// </summary>
    public static class AttendanceScoreCalculator
    {
        public const int Scale = 4;
        public const decimal MaxScore = 10m;

        public static decimal Percent(int presentDays, int workingDays)
        {
            if (workingDays <= 0) return 0m;
            int present = Math.Max(0, Math.Min(presentDays, workingDays));
            return Round(present * 100m / workingDays);
        }

        /// <summary>0..10 score; 100% attendance = 10. Linear by default.</summary>
        public static decimal Score(decimal percent) => Round(Math.Max(0m, Math.Min(percent, 100m)) / 100m * MaxScore);

        public static decimal Round(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);
    }
}
