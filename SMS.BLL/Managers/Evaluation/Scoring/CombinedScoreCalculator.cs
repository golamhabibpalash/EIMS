using System;
using System.Collections.Generic;
using System.Linq;

namespace SMS.BLL.Managers.Evaluation.Scoring
{
    /// <summary>
    /// Blends the voting, attendance and management components into one combined performance score.
    /// All inputs are expected on the same 0..10 scale. Weights are renormalised across the components
    /// that are actually present, so a disabled/absent component never silently drags the score to
    /// zero. The raw voting score is passed through untouched by callers — this only produces the blend.
    /// </summary>
    public static class CombinedScoreCalculator
    {
        public const int Scale = 4;

        public static decimal? Combine(
            decimal? voting, decimal votingWeight,
            decimal? attendance, decimal attendanceWeight,
            decimal? management, decimal managementWeight)
        {
            var parts = new List<(decimal Value, decimal Weight)>();
            if (voting.HasValue) parts.Add((voting.Value, votingWeight));
            if (attendance.HasValue) parts.Add((attendance.Value, attendanceWeight));
            if (management.HasValue) parts.Add((management.Value, managementWeight));
            if (parts.Count == 0) return null;

            decimal totalWeight = parts.Sum(p => p.Weight);
            if (totalWeight <= 0m) return Round(parts.Average(p => p.Value));
            return Round(parts.Sum(p => p.Value * p.Weight) / totalWeight);
        }

        public static decimal Round(decimal value) => Math.Round(value, Scale, MidpointRounding.AwayFromZero);
    }
}
