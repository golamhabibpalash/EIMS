using SMS.Entities;
using SMS_App.Localization;
using Xunit;

namespace SMS.Tests.Institutes
{
    /// <summary>The name at the top of the page follows the user's language; English when no Bangla name is set.</summary>
    public class InstituteDisplayNameTests
    {
        private static Institute School(string bangla) => new() { Name = "Jamia Islamia Wahedia", NameBangla = bangla };

        [Fact]
        public void English_users_see_the_English_name() =>
            Assert.Equal("Jamia Islamia Wahedia", InstituteDisplayName.For(School("জামিয়া ইসলামিয়া ওয়াহেদিয়া"), bangla: false));

        [Fact]
        public void Bangla_users_see_the_Bangla_name() =>
            Assert.Equal("জামিয়া ইসলামিয়া ওয়াহেদিয়া", InstituteDisplayName.For(School(" জামিয়া ইসলামিয়া ওয়াহেদিয়া "), bangla: true));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Bangla_users_see_the_English_name_when_no_Bangla_name_is_set(string bangla) =>
            Assert.Equal("Jamia Islamia Wahedia", InstituteDisplayName.For(School(bangla), bangla: true));

        [Fact]
        public void No_institute_gives_no_name() => Assert.Null(InstituteDisplayName.For(null, bangla: true));
    }
}
