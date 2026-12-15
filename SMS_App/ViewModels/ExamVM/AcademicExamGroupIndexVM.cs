using SMS.Entities;

namespace SMS_App.ViewModels.ExamVM
{
    public class AcademicExamGroupIndexVM:AcademicExamGroup
    {
        public int NumberOfProcessResults { get; set; }

        /// <summary>Details page: classes whose result is processed → true when it is out of date.</summary>
        public System.Collections.Generic.Dictionary<int, bool> ProcessedResults { get; set; } = new();
    }
}
