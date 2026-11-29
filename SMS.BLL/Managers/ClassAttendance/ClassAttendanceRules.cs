using SMS.Entities;
using SMS.Entities.AdditionalModels;
using SMS.Entities.Utilities;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SMS.BLL.Managers.ClassAttendance
{
    /// <summary>
    /// Pure rules of the class / section attendance screen. Attendance is a punch in
    /// Tran_MachineRawPunch: present = at least one punch that day, absent = none.
    /// Machine punches are never touched here; staff only add, re-time or remove the
    /// manual punch (ISManual 'Y') of a student the machine has not seen today.
    /// </summary>
    public static class ClassAttendanceRules
    {
        public const char ManualFlag = 'Y';
        /// <summary>MachineNo the existing single-student manual page writes for a manual punch.</summary>
        public const string ManualMachineNo = "0";
        /// <summary>A manual time may be this far ahead of the clock (the page's clock vs the server's).</summary>
        public static readonly TimeSpan FutureTolerance = TimeSpan.FromMinutes(2);

        /// <summary>
        /// The PIN a new manual punch is stored under: the student's machine PIN, else UniqueId,
        /// else roll - the first of <see cref="AttendancePinMatcher.StudentPins"/>, so every other
        /// attendance screen and report finds it.
        /// </summary>
        public static string PrimaryPin(ClassAttendanceStudent s) =>
            AttendancePinMatcher.StudentPins(s.MachineUserId, s.UniqueId, s.ClassRoll).FirstOrDefault();

        /// <summary>Today's punches of one student (same matching as every other attendance screen).</summary>
        public static List<AttendancePunchInfo> PunchesOf(ClassAttendanceStudent s, ILookup<string, AttendancePunchInfo> punchesByPin)
        {
            return AttendancePinMatcher.StudentPins(s.MachineUserId, s.UniqueId, s.ClassRoll)
                .Select(AttendancePinMatcher.Normalize)
                .Where(p => p != null)
                .Distinct()
                .SelectMany(p => punchesByPin[p])
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .OrderBy(p => p.PunchDatetime)
                .ToList();
        }

        public static ILookup<string, AttendancePunchInfo> IndexByPin(IEnumerable<AttendancePunchInfo> punches) =>
            punches.Where(p => AttendancePinMatcher.Normalize(p.CardNo) != null)
                   .ToLookup(p => AttendancePinMatcher.Normalize(p.CardNo));

        public static ClassAttendanceRow Row(ClassAttendanceStudent student, IReadOnlyList<AttendancePunchInfo> punches)
        {
            var machine = punches.Where(p => !p.IsManual).OrderBy(p => p.PunchDatetime).FirstOrDefault();
            if (machine != null)
                return new ClassAttendanceRow { Student = student, Source = AttendanceSource.Machine, PunchTime = machine.PunchDatetime };

            var manual = punches.Where(p => p.IsManual).OrderBy(p => p.PunchDatetime).FirstOrDefault();
            return manual != null
                ? new ClassAttendanceRow { Student = student, Source = AttendanceSource.Manual, PunchTime = manual.PunchDatetime }
                : new ClassAttendanceRow { Student = student, Source = AttendanceSource.None };
        }

        public static List<ClassAttendanceRow> Rows(IEnumerable<ClassAttendanceStudent> students, IEnumerable<AttendancePunchInfo> punchesOfDay)
        {
            var byPin = IndexByPin(punchesOfDay);
            return students.Select(s => Row(s, PunchesOf(s, byPin))).ToList();
        }

        /// <summary>"HH:mm" (or "HH:mm:ss") as a time of day; null when blank or malformed.</summary>
        public static TimeSpan? ParseTime(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return TimeSpan.TryParseExact(value.Trim(), new[] { @"hh\:mm", @"hh\:mm\:ss", @"h\:mm" },
                       CultureInfo.InvariantCulture, out var t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1)
                ? t
                : null;
        }

        /// <summary>What to do in the database for one student's submitted attendance.</summary>
        public sealed class Plan
        {
            public Tran_MachineRawPunch Add { get; set; }
            public (int Id, DateTime At)? Retime { get; set; }
            public List<int> Remove { get; } = new();
            public PlanOutcome Outcome { get; set; }
        }

        public enum PlanOutcome { Unchanged, MarkedPresent, TimeUpdated, MarkedAbsent, SkippedMachine }

        /// <param name="existing">The student's punches today, read inside the save transaction.</param>
        /// <param name="punchAt">Today's date with the chosen time (for a present student).</param>
        public static Plan Decide(ClassAttendanceStudent student, IReadOnlyList<AttendancePunchInfo> existing, bool present, DateTime punchAt)
        {
            var plan = new Plan();

            // A machine punch is the record of the day: never overwritten, re-timed or deleted here.
            if (existing.Any(p => !p.IsManual))
            {
                plan.Outcome = PlanOutcome.SkippedMachine;
                return plan;
            }

            var manual = existing.Where(p => p.IsManual).OrderBy(p => p.PunchDatetime).ToList();

            if (!present)
            {
                plan.Remove.AddRange(manual.Select(p => p.Id));
                plan.Outcome = manual.Count > 0 ? PlanOutcome.MarkedAbsent : PlanOutcome.Unchanged;
                return plan;
            }

            if (manual.Count == 0)
            {
                plan.Add = new Tran_MachineRawPunch
                {
                    CardNo = PrimaryPin(student),
                    PunchDatetime = punchAt,
                    P_Day = punchAt.DayOfWeek.ToString()[0],
                    ISManual = ManualFlag,
                    MachineNo = ManualMachineNo,
                    IsSynced = false
                };
                plan.Outcome = PlanOutcome.MarkedPresent;
                return plan;
            }

            // Keep one manual punch per student and day; extra manual duplicates are removed.
            var keep = manual[0];
            plan.Remove.AddRange(manual.Skip(1).Select(p => p.Id));
            if (keep.PunchDatetime != punchAt)
            {
                plan.Retime = (keep.Id, punchAt);
                plan.Outcome = PlanOutcome.TimeUpdated;
            }
            else
            {
                plan.Outcome = plan.Remove.Count > 0 ? PlanOutcome.TimeUpdated : PlanOutcome.Unchanged;
            }
            return plan;
        }
    }
}
