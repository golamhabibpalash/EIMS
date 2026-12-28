using SMS_App.Utilities.Students;
using Xunit;

namespace SMS.Tests.Students;

public class StudentAdmissionSmsTests
{
    [Fact]
    public void Build_ConfirmsAdmissionAndCarriesLogin()
    {
        var text = StudentAdmissionSms.Build("Rahim Uddin", "Six", "2027", "2706001", "270012", "aB3dE9", "Unity School");

        Assert.Equal("Admission confirmed: Rahim Uddin, Class Six, Session 2027, Roll 2706001.\nLogin ID: 270012\nPassword: aB3dE9\n-Unity School", text);
    }

    [Fact]
    public void Build_WithoutLogin_OmitsLoginLines()
    {
        var text = StudentAdmissionSms.Build("Rahim", "Six", null, "2706001", null, null, null);

        Assert.Equal("Admission confirmed: Rahim, Class Six, Roll 2706001.", text);
    }

    [Theory]
    [InlineData("01711111111", "01822222222", "01711111111")]
    [InlineData("", "01822222222", "01822222222")]
    [InlineData(null, null, null)]
    public void Recipient_PrefersStudentPhone(string phone, string guardian, string expected)
    {
        Assert.Equal(expected, StudentAdmissionSms.Recipient(phone, guardian));
    }
}
