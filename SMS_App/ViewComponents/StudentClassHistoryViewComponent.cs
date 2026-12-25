using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SMS.BLL.Contracts;
using SMS.Entities.Enums;

namespace SMS_App.ViewComponents
{
    /// <summary>
    /// A student's class in each past session (Students › Promotion history), shown on the
    /// student's Details page. Renders nothing when there is no history (or the table is missing).
    /// </summary>
    public class StudentClassHistoryViewComponent : ViewComponent
    {
        private readonly IStudentPromotionManager _promotions;
        private readonly IAcademicSessionManager _sessions;
        private readonly IAcademicClassManager _classes;
        private readonly IAcademicSectionManager _sections;
        private readonly ILogger<StudentClassHistoryViewComponent> _logger;

        public StudentClassHistoryViewComponent(IStudentPromotionManager promotions, IAcademicSessionManager sessions,
            IAcademicClassManager classes, IAcademicSectionManager sections, ILogger<StudentClassHistoryViewComponent> logger)
        {
            _promotions = promotions;
            _sessions = sessions;
            _classes = classes;
            _sections = sections;
            _logger = logger;
        }

        public sealed record Row(string Session, string Class, string Section, int ClassRoll, StudentPromotionOutcome Outcome,
            string ToSession, string ToClass, int? ToClassRoll, DateTime Date);

        public async Task<IViewComponentResult> InvokeAsync(int studentId)
        {
            try
            {
                var history = await _promotions.GetHistoryAsync(studentId);
                if (history.Count == 0) return Content("");
                var sessions = (await _sessions.GetAllAsync()).ToDictionary(s => s.Id, s => s.Name);
                var classes = (await _classes.GetAllAsync()).ToDictionary(c => c.Id, c => c.Name);
                var sections = (await _sections.GetAllAsync()).ToDictionary(s => s.Id, s => s.Name);
                string Name(Dictionary<int, string> names, int? id) => id is int i && names.TryGetValue(i, out var n) ? n : "";

                var rows = history.Select(h => new Row(
                    Name(sessions, h.AcademicSessionId), Name(classes, h.AcademicClassId), Name(sections, h.AcademicSectionId), h.ClassRoll,
                    h.Outcome, Name(sessions, h.ToAcademicSessionId), Name(classes, h.ToAcademicClassId), h.ToClassRoll, h.CreatedAt)).ToList();
                return View(rows);
            }
            catch (Exception ex)
            {
                // A school whose database has not got the history table yet still shows the page.
                _logger.LogWarning(ex, "Student class history unavailable for student {StudentId}", studentId);
                return Content("");
            }
        }
    }
}
