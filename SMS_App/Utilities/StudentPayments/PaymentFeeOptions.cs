using System;
using System.Collections.Generic;
using System.Linq;
using SMS.Entities;

namespace SMS_App.Utilities.StudentPayments;

/// <summary>
/// Rules for the "Payment For" list on the Payment page, for one student, session and class.
/// </summary>
/// <summary>One "Payment For" choice: the class fee, its fee head, and what this student pays.</summary>
public sealed record PaymentFeeOption(int ClassFeeId, int StudentFeeHeadId, string Name, double Amount);

public static class PaymentFeeOptions
{
    /// <summary>
    /// A student pays the admission fee in the session of the year they were admitted and the
    /// session fee in every later session, so the other one is left out of the list.
    /// Returns the fee head name to leave out, or null when the session year can't be read.
    /// </summary>
    public static string ExcludedFeeHeadName(bool residential, DateTime admissionDate, string sessionName)
    {
        var year = SessionYear(sessionName);
        if (year == null) return null;
        var admittedThisSession = year == admissionDate.Year;
        var name = admittedThisSession ? "Session Fee" : "Admission Fee";
        return residential ? name + " Residential" : name;
    }

    /// <summary>
    /// The fees the student can pay in this session, in fee head order: the admission or session
    /// fee as above, no monthly fee for months before admission in the admission year, and the
    /// student's own allocated amount where a fee allocation (waiver) is set.
    /// </summary>
    public static List<PaymentFeeOption> For(IEnumerable<ClassFeeList> classFees, Student student, string sessionName,
        IEnumerable<StudentFeeAllocation> allocations = null)
    {
        var excluded = ExcludedFeeHeadName(student.IsResidential, student.AdmissionDate, sessionName);
        var admissionSession = SessionYear(sessionName) == student.AdmissionDate.Year;
        var allocated = (allocations ?? Enumerable.Empty<StudentFeeAllocation>())
            .Where(a => a.IsActive && a.ClassFeeListId > 0)
            .GroupBy(a => a.ClassFeeListId.Value)
            .ToDictionary(g => g.Key, g => g.Last().AllocatedAmount);

        return (classFees ?? Enumerable.Empty<ClassFeeList>())
            .Where(f => f.StudentFeeHead != null)
            .Where(f => excluded == null || !string.Equals(f.StudentFeeHead.Name?.Trim(), excluded, StringComparison.OrdinalIgnoreCase))
            .Where(f => !(admissionSession && f.SL is >= 1 and <= 12 && f.SL < student.AdmissionDate.Month))
            .OrderBy(f => f.StudentFeeHead.SL)
            .ThenBy(f => f.SL)
            .ThenBy(f => f.StudentFeeHead.Name)
            .Select(f => new PaymentFeeOption(f.Id, f.StudentFeeHeadId, f.StudentFeeHead.Name,
                allocated.TryGetValue(f.Id, out var amount) ? amount : f.Amount))
            .ToList();
    }

    /// <summary>
    /// The class to collect for in a session: the class of the student's last payment in that
    /// session, otherwise the student's own class.
    /// </summary>
    public static int ClassFor(Student student, int sessionId, IEnumerable<(int SessionId, DateTime PaidAt, int ClassId)> earlierPayments)
    {
        var last = (earlierPayments ?? Enumerable.Empty<(int SessionId, DateTime PaidAt, int ClassId)>())
            .Where(p => p.SessionId == sessionId && p.ClassId > 0)
            .OrderByDescending(p => p.PaidAt)
            .FirstOrDefault();
        return last.ClassId > 0 ? last.ClassId : student.AcademicClassId;
    }

    private static int? SessionYear(string sessionName)
    {
        var s = sessionName?.Trim();
        if (string.IsNullOrEmpty(s) || s.Length < 4) return null;
        return int.TryParse(s[^4..], out var y) ? y : null;
    }
}
