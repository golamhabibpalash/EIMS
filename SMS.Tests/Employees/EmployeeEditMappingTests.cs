using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using SMS.Entities;
using SMS_App.Utilities.AutoMapperConfiguration;
using SMS_App.ViewModels.Employees;
using Xunit;

namespace SMS.Tests.Employees
{
    /// <summary>
    /// The nominee phone is stored as a number, 0 meaning none. The Edit page used to show "0" and
    /// refuse it as an invalid phone, so an employee saved without a nominee phone could not be edited.
    /// </summary>
    public class EmployeeEditMappingTests
    {
        private static IMapper Mapper() => new ServiceCollection().AddLogging()
            .AddAutoMapper(cfg => cfg.AddProfile<AutoMapperProfile>())
            .BuildServiceProvider().GetRequiredService<IMapper>();

        [Theory]
        [InlineData(0L, null)]
        [InlineData(1712345678L, "01712345678")]
        public void Nominee_phone_is_shown_empty_when_none(long stored, string shown) =>
            Assert.Equal(shown, Mapper().Map<EmployeeEditVM>(new Employee { EmployeeName = "A", NomineePhone = stored }).NomineePhone);

        [Theory]
        [InlineData(null, 0L)]
        [InlineData("", 0L)]
        [InlineData(" 01712345678 ", 1712345678L)]
        public void Nominee_phone_saves_back_as_a_number(string typed, long saved)
        {
            var vm = new EmployeeEditVM { EmployeeName = "A", EmployeeNameBangla = "A", Phone = "01700000000", Email = "a@b.c", NomineePhone = typed };
            Assert.Equal(saved, Mapper().Map<Employee>(vm).NomineePhone);
        }
    }
}
