using Microsoft.AspNetCore.Http;
using SMS_App.Utilities.Security;
using Xunit;

namespace SMS.Tests.Security
{
    /// <summary>Identity documents are never served by direct URL; photos still are.</summary>
    public class PrivateUploadsGuardTests
    {
        [Theory]
        [InlineData("/Images/Employee/NID/e_NID_1990123456789.jpg")]
        [InlineData("/images/employee/nid/2_NID_.png")]
        [InlineData("/Images/Student/S_DOB_15012018_.jpg")]
        [InlineData("/Images/Student/S_DOB_15012018_180115701.pdf")]
        [InlineData("/Images/Student/S_15012018_2701901.jpg")]
        public void Identity_documents_are_blocked(string path) => Assert.True(PrivateUploadsGuard.IsPrivate(new PathString(path)));

        [Theory]
        [InlineData("/Images/Student/S_2027_180115701.jpg")]
        [InlineData("/Images/Student/noimage.jpg")]
        [InlineData("/Images/Employee/photo/e_2026_01700000903.jpg")]
        [InlineData("/Images/Institute/logo.png")]
        [InlineData("/Students/BirthCertificate/1")]
        public void Photos_and_pages_are_not_blocked(string path) => Assert.False(PrivateUploadsGuard.IsPrivate(new PathString(path)));
    }
}
