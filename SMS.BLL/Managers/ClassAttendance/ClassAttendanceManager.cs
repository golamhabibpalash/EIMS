using SMS.BLL.Contracts;
using SMS.DAL.Contracts;
using SMS.Entities;
using SMS.Entities.AdditionalModels;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.BLL.Managers.ClassAttendance
{
    /// <summary>
    /// Class / section attendance for the current day. The caller supplies "now" in the
    /// institute's time zone; the day is always derived from it on the server, never taken
    /// from the client, so earlier or later days cannot be written.
    /// </summary>
    public class ClassAttendanceManager : IClassAttendanceManager
    {
        public const string DateFormat = "yyyy-MM-dd";

        private readonly IAttendanceMachineRepository _punches;

        public ClassAttendanceManager(IAttendanceMachineRepository punches)
        {
            _punches = punches;
        }

        public async Task<List<ClassAttendanceRow>> GetClassAttendanceAsync(int classId, int? sectionId, DateTime now)
        {
            if (classId <= 0) return new List<ClassAttendanceRow>();

            var students = await _punches.GetClassAttendanceStudentsAsync(classId, sectionId);
            if (students.Count == 0) return new List<ClassAttendanceRow>();

            var punchesOfDay = await _punches.GetPunchInfoForDayAsync(now.Date);
            return ClassAttendanceRules.Rows(students, punchesOfDay);
        }

        public async Task<ManualAttendanceResult> SaveAsync(ManualAttendanceRequest request, DateTime now)
        {
            var today = now.Date;

            if (request == null || request.ClassId <= 0)
                return ManualAttendanceResult.Fail("Select a class first.");

            // The page carries the day it was opened for. Anything but today is refused - a page
            // left open past midnight, or a hand-made request for another day.
            if (!DateTime.TryParseExact(request.Date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var pageDay)
                || pageDay.Date != today)
                return ManualAttendanceResult.Fail("Attendance can only be recorded for today. Reload the page and try again.");

            var changes = request.Changes ?? new List<ManualAttendanceChange>();
            if (changes.Count == 0)
                return ManualAttendanceResult.Fail("There are no changes to save.");
            if (changes.Select(c => c.StudentId).Distinct().Count() != changes.Count)
                return ManualAttendanceResult.Fail("A student appears more than once in the submission.");

            // Every submitted student must belong to the class (and section) on screen.
            var students = (await _punches.GetClassAttendanceStudentsAsync(request.ClassId, request.SectionId))
                .ToDictionary(s => s.StudentId);
            if (changes.Any(c => !students.ContainsKey(c.StudentId)))
                return ManualAttendanceResult.Fail("Some students are not in the selected class or section. Reload the page and try again.");

            var punchTimes = new Dictionary<int, DateTime>();
            foreach (var change in changes.Where(c => c.Present))
            {
                var student = students[change.StudentId];
                if (ClassAttendanceRules.PrimaryPin(student) == null)
                    return ManualAttendanceResult.Fail("This student has no roll, ID or machine PIN, so attendance cannot be recorded.", student.StudentId);

                // No time means "now" (the page fills in the current time by default).
                var time = string.IsNullOrWhiteSpace(change.Time)
                    ? new TimeSpan(now.Hour, now.Minute, 0)
                    : ClassAttendanceRules.ParseTime(change.Time);
                if (time == null)
                    return ManualAttendanceResult.Fail("Enter a valid time.", student.StudentId);

                var at = today.Add(time.Value);
                if (at > now + ClassAttendanceRules.FutureTolerance)
                    return ManualAttendanceResult.Fail("The attendance time cannot be later than now.", student.StudentId);
                punchTimes[change.StudentId] = at;
            }

            return await _punches.ExecuteInTransactionAsync(async () =>
            {
                // Re-read inside the transaction: a machine punch that arrived after the page was
                // loaded wins, and a second staff member's save is seen, never duplicated.
                var byPin = ClassAttendanceRules.IndexByPin(await _punches.GetPunchInfoForDayAsync(today));

                var result = new ManualAttendanceResult { Succeeded = true };
                var adds = new List<Tran_MachineRawPunch>();
                var retimes = new Dictionary<int, DateTime>();
                var removes = new HashSet<int>();

                foreach (var change in changes)
                {
                    var student = students[change.StudentId];
                    var existing = ClassAttendanceRules.PunchesOf(student, byPin);
                    var plan = ClassAttendanceRules.Decide(student, existing, change.Present,
                        change.Present ? punchTimes[change.StudentId] : today);

                    if (plan.Add != null) adds.Add(plan.Add);
                    if (plan.Retime is { } r) retimes[r.Id] = r.At;
                    foreach (var id in plan.Remove) removes.Add(id);

                    switch (plan.Outcome)
                    {
                        case ClassAttendanceRules.PlanOutcome.MarkedPresent: result.MarkedPresent++; break;
                        case ClassAttendanceRules.PlanOutcome.TimeUpdated: result.TimeUpdated++; break;
                        case ClassAttendanceRules.PlanOutcome.MarkedAbsent: result.MarkedAbsent++; break;
                        case ClassAttendanceRules.PlanOutcome.SkippedMachine: result.SkippedMachine++; break;
                        default: result.Unchanged++; break;
                    }
                }

                if (adds.Count > 0 || retimes.Count > 0 || removes.Count > 0)
                    await _punches.ApplyPunchChangesAsync(adds, retimes, removes);
                return result;
            }, r => r.Succeeded);
        }
    }
}
