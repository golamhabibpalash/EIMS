using System;
using System.Collections.Generic;
using System.Linq;
using SMS.Entities;
using SMS_App.Utilities.StudentPayments;
using Xunit;

namespace SMS.Tests.StudentPayments
{
    /// <summary>The "Payment For" list on the Payment page follows the chosen session, class and student.</summary>
    public class PaymentFeeOptionsTests
    {
        private static Student Pupil(bool residential = false, int admittedYear = 2025) =>
            new() { Id = 1, AcademicClassId = 7, IsResidential = residential, AdmissionDate = new DateTime(admittedYear, 1, 10) };

        private static ClassFeeList Fee(int id, string head, int sl) =>
            new() { Id = id, StudentFeeHeadId = id * 10, Amount = id * 100, StudentFeeHead = new StudentFeeHead { Id = id * 10, Name = head, SL = sl } };

        private static List<ClassFeeList> Fees() => new() { Fee(3, "Tuition Fee", 3), Fee(1, "Admission Fee", 1), Fee(2, "Session Fee", 2) };

        [Fact]
        public void Admission_session_shows_admission_fee_not_session_fee() =>
            Assert.Equal(new[] { "Admission Fee", "Tuition Fee" },
                PaymentFeeOptions.For(Fees(), Pupil(admittedYear: 2025), "2025").Select(f => f.Name));

        [Fact]
        public void Later_session_shows_session_fee_not_admission_fee() =>
            Assert.Equal(new[] { "Session Fee", "Tuition Fee" },
                PaymentFeeOptions.For(Fees(), Pupil(admittedYear: 2024), "Session 2025").Select(f => f.Name));

        [Theory]
        [InlineData(true, 2025, "Session Fee Residential")]
        [InlineData(true, 2024, "Admission Fee Residential")]
        [InlineData(false, 2025, "Session Fee")]
        public void Residential_students_use_the_residential_fee_names(bool residential, int admitted, string excluded) =>
            Assert.Equal(excluded, PaymentFeeOptions.ExcludedFeeHeadName(residential, new DateTime(admitted, 3, 1), "2025"));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("New")]
        public void Unreadable_session_year_leaves_every_fee(string sessionName) =>
            Assert.Equal(3, PaymentFeeOptions.For(Fees(), Pupil(), sessionName).Count);

        [Fact]
        public void Admission_session_leaves_out_monthly_fees_before_the_admission_month()
        {
            var months = new List<ClassFeeList> { Fee(11, "January Fee", 4), Fee(12, "March Fee", 4), Fee(13, "April Fee", 4) };
            months[0].SL = 1; months[1].SL = 3; months[2].SL = 4;
            var pupil = Pupil(admittedYear: 2025); pupil.AdmissionDate = new DateTime(2025, 3, 15);
            Assert.Equal(new[] { "March Fee", "April Fee" }, PaymentFeeOptions.For(months, pupil, "2025").Select(f => f.Name));
            Assert.Equal(3, PaymentFeeOptions.For(months, pupil, "2026").Count);
        }

        [Fact]
        public void Student_fee_allocation_replaces_the_class_amount()
        {
            var allocations = new List<StudentFeeAllocation>
            {
                new() { ClassFeeListId = 3, AllocatedAmount = 150, IsActive = true },
                new() { ClassFeeListId = 2, AllocatedAmount = 10, IsActive = false },
            };
            var options = PaymentFeeOptions.For(Fees(), Pupil(admittedYear: 2024), "2025", allocations);
            Assert.Equal(150, options.Single(o => o.Name == "Tuition Fee").Amount);
            Assert.Equal(200, options.Single(o => o.Name == "Session Fee").Amount);
        }

        [Fact]
        public void Class_comes_from_the_last_payment_in_that_session()
        {
            var earlier = new List<(int, DateTime, int)>
            {
                (5, new DateTime(2024, 2, 1), 4),
                (5, new DateTime(2024, 6, 1), 5),
                (6, new DateTime(2025, 2, 1), 7),
            };
            Assert.Equal(5, PaymentFeeOptions.ClassFor(Pupil(), 5, earlier));
        }

        [Fact]
        public void Without_payments_in_that_session_the_students_own_class_is_used() =>
            Assert.Equal(7, PaymentFeeOptions.ClassFor(Pupil(), 9, new List<(int, DateTime, int)> { (5, DateTime.Today, 4) }));
    }
}
