using SMS.Entities;
using System.Collections.Generic;

namespace SMS_App.ViewModels.ClassFeeLists
{
    /// <summary>Student Fees › Class Fee Setup list, filtered by session and class (0 = all).</summary>
    public class ClassFeeListIndexVM
    {
        public List<ClassFeeList> Fees { get; set; } = new();
        public List<AcademicSession> Sessions { get; set; } = new();
        public List<AcademicClass> Classes { get; set; } = new();
        public int SessionId { get; set; }
        public int ClassId { get; set; }
        public int CurrentSessionId { get; set; }
        public int TotalCount { get; set; }

        /// <summary>User id → user name, for the Created By / Updated By columns.</summary>
        public Dictionary<string, string> UserNames { get; set; } = new();

        public string UserName(string id) =>
            string.IsNullOrEmpty(id) ? "" : UserNames.TryGetValue(id, out var name) ? name : "N/F";
    }

    /// <summary>Applies the session / class filter (0 = all) to the class fee rows.</summary>
    public static class ClassFeeListFilter
    {
        public static IEnumerable<ClassFeeList> Apply(IEnumerable<ClassFeeList> fees, int sessionId, int classId)
        {
            foreach (var fee in fees ?? new List<ClassFeeList>())
            {
                if (sessionId > 0 && fee.AcademicSessionId != sessionId) continue;
                if (classId > 0 && fee.AcademicClassId != classId) continue;
                yield return fee;
            }
        }
    }
}
