using System.Collections.Generic;
using System.Linq;

namespace SMS_App.Utilities.Students;

/// <summary>
/// The SMS sent when a student is added on Students/Create: confirms the
/// admission (class, session, roll) and carries the new login. One message,
/// so a school pays for one SMS per admission.
/// </summary>
public static class StudentAdmissionSms
{
    public static string Build(string studentName, string className, string sessionName, string classRoll,
        string loginId, string password, string instituteName)
    {
        var placement = new List<string>();
        if (!string.IsNullOrWhiteSpace(className)) placement.Add("Class " + className.Trim());
        if (!string.IsNullOrWhiteSpace(sessionName)) placement.Add("Session " + sessionName.Trim());
        if (!string.IsNullOrWhiteSpace(classRoll)) placement.Add("Roll " + classRoll.Trim());

        var text = "Admission confirmed: " + (studentName ?? string.Empty).Trim();
        if (placement.Count > 0) text += ", " + string.Join(", ", placement);
        text += ".";

        if (!string.IsNullOrWhiteSpace(loginId))
        {
            text += "\nLogin ID: " + loginId;
            if (!string.IsNullOrEmpty(password)) text += "\nPassword: " + password;
        }

        if (!string.IsNullOrWhiteSpace(instituteName)) text += "\n-" + instituteName.Trim();
        return text;
    }

    /// <summary>The number to text: the student's phone, else the guardian's.</summary>
    public static string Recipient(string phoneNo, string guardianPhone) =>
        new[] { phoneNo, guardianPhone }.Select(p => p?.Trim()).FirstOrDefault(p => !string.IsNullOrEmpty(p));
}
