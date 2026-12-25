using System.Collections.Generic;
using System.Linq;
using SMS.Entities;
using SMS_App.ViewModels.ClassFeeLists;
using Xunit;

namespace SMS.Tests.StudentPayments
{
    /// <summary>Class Fee Setup list filter: by session and class, 0 meaning all.</summary>
    public class ClassFeeListFilterTests
    {
        private static readonly List<ClassFeeList> Fees = new()
        {
            new() { Id = 1, AcademicSessionId = 1, AcademicClassId = 6 },
            new() { Id = 2, AcademicSessionId = 1, AcademicClassId = 7 },
            new() { Id = 3, AcademicSessionId = 2, AcademicClassId = 6 },
            new() { Id = 4, AcademicSessionId = 2, AcademicClassId = 7 },
        };

        [Theory]
        [InlineData(0, 0, new[] { 1, 2, 3, 4 })]
        [InlineData(2, 0, new[] { 3, 4 })]
        [InlineData(0, 6, new[] { 1, 3 })]
        [InlineData(1, 7, new[] { 2 })]
        [InlineData(3, 0, new int[0])]
        public void Filters_by_session_and_class(int session, int academicClass, int[] expected) =>
            Assert.Equal(expected, ClassFeeListFilter.Apply(Fees, session, academicClass).Select(f => f.Id));

        [Fact]
        public void Unknown_user_shows_NF_and_empty_id_shows_nothing()
        {
            var vm = new ClassFeeListIndexVM { UserNames = new() { ["u1"] = "admin" } };
            Assert.Equal("admin", vm.UserName("u1"));
            Assert.Equal("N/F", vm.UserName("u2"));
            Assert.Equal("", vm.UserName(null));
        }
    }
}
