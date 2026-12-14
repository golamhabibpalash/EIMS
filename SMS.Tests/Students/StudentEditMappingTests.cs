using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using SMS.Entities;
using SMS_App.Utilities.AutoMapperConfiguration;
using SMS_App.ViewModels.Students;
using Xunit;

namespace SMS.Tests.Students
{
    /// <summary>
    /// The student Edit page maps the stored student onto StudentEditVM. Phones must come through as
    /// 11-digit text: a blank guardian phone ('' from a bulk upload) used to crash the page, and a
    /// numeric field dropped the leading 0.
    /// </summary>
    public class StudentEditMappingTests
    {
        private static IMapper Mapper() => new ServiceCollection().AddLogging()
            .AddAutoMapper(cfg => cfg.AddProfile<AutoMapperProfile>())
            .BuildServiceProvider().GetRequiredService<IMapper>();

        [Theory]
        [InlineData("", "")]
        [InlineData(null, "")]
        [InlineData("01812345678", "01812345678")]
        [InlineData("1812345678", "01812345678")]
        public void Guardian_phone_maps_to_the_edit_page_without_failing(string stored, string shown)
        {
            var vm = Mapper().Map<StudentEditVM>(new Student { Name = "A", PhoneNo = "1712345678", GuardianPhone = stored });

            Assert.Equal(shown, vm.GuardianPhone);
            Assert.Equal("01712345678", vm.PhoneNo);
        }
    }
}
