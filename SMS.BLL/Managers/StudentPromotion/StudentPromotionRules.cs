using SMS.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SMS.BLL.Managers.StudentPromotion
{
    /// <summary>One student's planned move.</summary>
    public sealed record PlannedPromotion(Student Student, StudentPromotionAction Action, int? NewClassId, int? NewSectionId, int? NewClassRoll);

    /// <summary>
    /// Pure rules for Students › Promotion. A class roll is the last two digits of the session year,
    /// the two-digit class serial and the three-digit roll (2706001 = session '27, class 6, roll 1),
    /// so a promoted student gets a new roll; the three-digit part is kept unless staff change it.
    /// </summary>
    public static class StudentPromotionRules
    {
        public const int MaxRoll = 999;

        /// <summary>The three-digit roll inside a full class roll (2706001 → 1).</summary>
        public static int RollPart(int classRoll) => Math.Abs(classRoll) % 1000;

        /// <summary>Session year digits + 2-digit class serial + 3-digit roll; null when the session name has no year.</summary>
        public static int? BuildClassRoll(string sessionName, int classSerial, int roll)
        {
            var digits = new string((sessionName ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length < 2 || roll < 1 || roll > MaxRoll || classSerial < 0 || classSerial > 99) return null;
            return int.Parse(digits[^2..] + classSerial.ToString("d2") + roll.ToString("d3"));
        }

        /// <summary>The year in a session name ("2026", "2025-2026" → the last four digits), or null.</summary>
        public static int? SessionYear(string sessionName)
        {
            var digits = new string((sessionName ?? "").Where(char.IsDigit).ToArray());
            return digits.Length >= 4 && int.TryParse(digits[^4..], out var year) ? year : null;
        }

        /// <summary>
        /// Checks the request against the class as it is now and plans each student's move.
        /// <paramref name="rollOwners"/>: full class roll → id of the student who has it.
        /// <paramref name="withHistory"/>: students already recorded for the source session.
        /// </summary>
        public static (List<PlannedPromotion> Plan, List<StudentPromotionError> Errors) Plan(
            StudentPromotionRequest request,
            AcademicSession fromSession, AcademicSession toSession,
            AcademicClass fromClass, AcademicClass toClass, AcademicSection toSection,
            IReadOnlyCollection<Student> classStudents,
            IReadOnlyDictionary<int, int> rollOwners,
            ISet<int> withHistory)
        {
            var errors = new List<StudentPromotionError>();
            var plan = new List<PlannedPromotion>();
            void Fail(string message, params object[] args) => errors.Add(new StudentPromotionError(null, message, args));

            if (fromSession == null || fromClass == null) { Fail("Choose the session and class to promote from."); return (plan, errors); }
            if (toSession == null) { Fail("Choose the new session."); return (plan, errors); }
            if (toSession.Id == fromSession.Id) { Fail("The new session must be different from {0}.", fromSession.Name); return (plan, errors); }
            var fromYear = SessionYear(fromSession.Name);
            var toYear = SessionYear(toSession.Name);
            if (fromYear != null && toYear != null && toYear <= fromYear)
            {
                Fail("The new session must come after {0}.", fromSession.Name);
                return (plan, errors);
            }

            var items = (request.Items ?? new()).Where(i => i.Action != StudentPromotionAction.Skip).ToList();
            if (items.Count == 0) { Fail("Choose at least one student to promote, keep in class or mark as left."); return (plan, errors); }

            var promoting = items.Any(i => i.Action == StudentPromotionAction.Promote);
            if (promoting)
            {
                if (toClass == null) { Fail("Choose the class to promote to."); return (plan, errors); }
                if (toClass.Id == fromClass.Id) { Fail("Promote to a different class; use \"Keep in class\" for students who stay in {0}.", fromClass.Name); return (plan, errors); }
                if (toSection != null && (toSection.AcademicClassId != toClass.Id || toSection.AcademicSessionId != toSession.Id))
                {
                    Fail("Section {0} is not a section of {1} in {2}.", toSection.Name, toClass.Name, toSession.Name);
                    return (plan, errors);
                }
            }

            var byId = classStudents.ToDictionary(s => s.Id);
            var seenStudents = new HashSet<int>();
            var newRolls = new Dictionary<int, Student>(); // full roll → student given it in this batch
            var movingIds = items.Where(i => i.Action != StudentPromotionAction.Leave).Select(i => i.StudentId).ToHashSet();

            foreach (var item in items)
            {
                if (!byId.TryGetValue(item.StudentId, out var student))
                {
                    errors.Add(new StudentPromotionError(item.StudentId, "A student in the list is no longer active in this class. Load the list again."));
                    continue;
                }
                if (!seenStudents.Add(student.Id)) continue;
                if (withHistory.Contains(student.Id))
                {
                    errors.Add(new StudentPromotionError(student.Id, "{0} already has a promotion recorded for {1}.", student.Name, fromSession.Name));
                    continue;
                }

                if (item.Action == StudentPromotionAction.Leave)
                {
                    plan.Add(new PlannedPromotion(student, item.Action, null, null, null));
                    continue;
                }

                var targetClass = item.Action == StudentPromotionAction.Promote ? toClass : fromClass;
                if (item.Roll < 1 || item.Roll > MaxRoll)
                {
                    errors.Add(new StudentPromotionError(student.Id, "The roll for {0} must be between 1 and 999.", student.Name));
                    continue;
                }
                var newRoll = BuildClassRoll(toSession.Name, targetClass.ClassSerial, item.Roll);
                if (newRoll == null)
                {
                    errors.Add(new StudentPromotionError(student.Id, "Cannot build a roll for {0}: the session name {1} has no year.", student.Name, toSession.Name));
                    continue;
                }
                if (newRolls.TryGetValue(newRoll.Value, out var other))
                {
                    errors.Add(new StudentPromotionError(student.Id, "Roll {0} is given to both {1} and {2}.", item.Roll, other.Name, student.Name));
                    continue;
                }
                if (rollOwners.TryGetValue(newRoll.Value, out var ownerId) && ownerId != student.Id && !movingIds.Contains(ownerId))
                {
                    errors.Add(new StudentPromotionError(student.Id, "Roll {0} in {1} ({2}) already belongs to another student.", item.Roll, targetClass.Name, toSession.Name));
                    continue;
                }
                newRolls[newRoll.Value] = student;
                var section = item.Action == StudentPromotionAction.Promote ? toSection?.Id : null;
                plan.Add(new PlannedPromotion(student, item.Action, targetClass.Id, section, newRoll));
            }

            return (plan, errors);
        }

        /// <summary>The full class rolls the request would give out, to look up who has them now.</summary>
        public static List<int> RequestedClassRolls(StudentPromotionRequest request, AcademicSession toSession, AcademicClass fromClass, AcademicClass toClass) =>
            (request.Items ?? new())
                .Where(i => i.Action is StudentPromotionAction.Promote or StudentPromotionAction.Repeat)
                .Select(i => BuildClassRoll(toSession?.Name, (i.Action == StudentPromotionAction.Promote ? toClass : fromClass)?.ClassSerial ?? -1, i.Roll))
                .Where(r => r != null).Select(r => r.Value).Distinct().ToList();
    }
}
