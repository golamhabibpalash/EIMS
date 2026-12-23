using Microsoft.AspNetCore.Http;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SMS_App.Utilities.Security
{
    /// <summary>
    /// Identity documents uploaded before they moved to private storage still sit in the public
    /// image folders: employees' NID cards (Images/Employee/NID/*) and students' birth certificates
    /// (Images/Student/S_DOB_* from Create, S_ddMMyyyy_* from Edit). Their names are guessable, so
    /// direct URLs are refused here, before the static file servers; the documents are shown only
    /// through permission-checked actions (StudentsController.BirthCertificate, EmployeesController.NidCard).
    /// Student photos (S_yyyy_*) are not affected.
    /// </summary>
    public static class PrivateUploadsGuard
    {
        private static readonly Regex BirthCertificate = new(@"^/images/student/s_(dob_|\d{8}_)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool IsPrivate(PathString path)
        {
            var value = path.Value ?? string.Empty;
            return value.StartsWith("/images/employee/nid/", StringComparison.OrdinalIgnoreCase)
                || BirthCertificate.IsMatch(value);
        }

        public static Task Refuse(HttpContext context)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }
    }
}
