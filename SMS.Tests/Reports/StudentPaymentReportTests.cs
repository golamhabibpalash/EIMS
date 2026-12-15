using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SMS.DAL.Repositories.Reports;
using SMS.DB;
using SMS.Entities;
using Xunit;

namespace SMS.Tests.Reports
{
    /// <summary>
    /// Reports › Student Payment Report: one row per fee paid, showing the fee head as Payment Type,
    /// with the Payment Type filter narrowing to that fee head.
    /// </summary>
    public class StudentPaymentReportTests
    {
        private readonly ReportRepository _repository;

        public StudentPaymentReportTests()
        {
            var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);

            db.AcademicClass.Add(new AcademicClass { Id = 6, Name = "Six", Status = true });
            db.Student.Add(new Student { Id = 1, Name = "Rafi", ClassRoll = 2606001, UniqueId = "1001", AcademicClassId = 6, AcademicSessionId = 1, Status = true });
            db.StudentFeeHead.AddRange(
                new StudentFeeHead { Id = 1, Name = "Admission Fee", SL = 0 },
                new StudentFeeHead { Id = 2, Name = "January Monthly Fee", SL = 1 });
            db.StudentPayment.Add(new StudentPayment
            {
                Id = 10, StudentId = 1, UniqueId = "1001", ReceiptNo = "R-1", PaidDate = new DateTime(2026, 12, 10), TotalPayment = 1500,
                StudentPaymentDetails =
                {
                    new StudentPaymentDetails { StudentFeeHeadId = 2, PaidAmount = 500 },
                    new StudentPaymentDetails { StudentFeeHeadId = 1, PaidAmount = 1000 },
                }
            });
            db.StudentPayment.Add(new StudentPayment
            {
                Id = 11, StudentId = 1, UniqueId = "1001", ReceiptNo = "R-2", PaidDate = new DateTime(2026, 11, 1), TotalPayment = 500,
                StudentPaymentDetails = { new StudentPaymentDetails { StudentFeeHeadId = 2, PaidAmount = 500 } }
            });
            db.SaveChanges();
            db.ChangeTracker.Clear();

            _repository = new ReportRepository(db);
        }

        [Fact]
        public async Task Each_fee_paid_is_a_row_named_by_its_fee_head_and_amounts_add_up()
        {
            var rows = await _repository.GetStudentPayment("2026-12-01", "2026-12-31", null, null);

            Assert.Equal(new[] { "Admission Fee", "January Monthly Fee" }, rows.Select(r => r.PaymentType));
            Assert.Equal(new[] { 1000d, 500d }, rows.Select(r => r.TotalPayment));
            Assert.Equal(1500, rows.Sum(r => r.TotalPayment));
            Assert.All(rows, r => Assert.Equal("R-1", r.ReceiptNo));
        }

        [Fact]
        public async Task The_payment_type_filter_keeps_only_that_fee_head()
        {
            var rows = await _repository.GetStudentPayment("2026-11-01", "2026-12-31", "6", null, studentFeeHeadId: 2);

            Assert.Equal(2, rows.Count);
            Assert.All(rows, r => Assert.Equal("January Monthly Fee", r.PaymentType));
            Assert.Equal(1000, rows.Sum(r => r.TotalPayment));
        }
    }
}
