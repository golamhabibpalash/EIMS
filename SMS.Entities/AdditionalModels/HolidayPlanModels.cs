using System.Collections.Generic;

namespace SMS.Entities.AdditionalModels
{
    /// <summary>One day chosen on the year holiday planner.</summary>
    public class HolidayPlanItem
    {
        /// <summary>yyyy-MM-dd.</summary>
        public string Date { get; set; }
        public string Name { get; set; }
        public int TypeId { get; set; }
    }

    public class HolidayPlanRequest
    {
        public int Year { get; set; }
        public List<HolidayPlanItem> Items { get; set; } = new();
    }

    public class HolidayPlanResult
    {
        public bool Succeeded { get; set; }
        public string Error { get; set; }
        /// <summary>Holiday records created (consecutive days with the same name and type share one).</summary>
        public int HolidaysAdded { get; set; }
        /// <summary>Days those records cover.</summary>
        public int DaysAdded { get; set; }
        /// <summary>Chosen days that were already holidays and were left as they were.</summary>
        public int DaysSkipped { get; set; }

        public static HolidayPlanResult Fail(string error) => new() { Error = error };
    }
}
