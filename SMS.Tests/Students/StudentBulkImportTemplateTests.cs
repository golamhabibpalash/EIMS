using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SMS.BLL.Managers;
using SMS.DAL.Repositories;
using SMS.DB;
using SMS.Entities;
using Xunit;

namespace SMS.Tests.Students
{
    /// <summary>
    /// Bulk upload template follows the paper Student Information Form (sections 01-04) and reads
    /// what the form asks for: first/last name, DD-MM-YYYY, Residential / Non-Residential and
    /// "Same as Present"; files in the older column order keep working.
    /// </summary>
    public class StudentBulkImportTemplateTests
    {
        private readonly StudentBulkImportManager _manager;

        public StudentBulkImportTemplateTests()
        {
            var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
                .Options);
            db.AcademicSession.Add(new AcademicSession { Id = 1, Name = "2026", Status = true });
            db.AcademicClass.Add(new AcademicClass { Id = 6, Name = "Six", Status = true });
            db.AcademicSection.Add(new AcademicSection { Id = 1, Name = "A", AcademicClassId = 6, AcademicSessionId = 1, Status = true });
            db.Religion.Add(new Religion { Id = 1, Name = "Islam" });
            db.Gender.Add(new Gender { Id = 1, Name = "Male" });
            db.Nationality.Add(new Nationality { Id = 1, Name = "Bangladeshi" });
            db.BloodGroup.Add(new BloodGroup { Id = 1, Name = "B+" });
            db.Division.Add(new Division { Id = 1, Name = "Rangpur" });
            db.District.Add(new District { Id = 1, Name = "Rangpur", DivisionId = 1, Status = true });
            db.Upazila.Add(new Upazila { Id = 1, Name = "Pirgacha", DistrictId = 1, Status = true });
            db.SaveChanges();
            db.ChangeTracker.Clear();

            var studentRepository = new StudentRepository(db);
            var studentManager = new StudentManager(studentRepository, null, null, null, null);
            _manager = new StudentBulkImportManager(
                studentManager,
                new AcademicClassManager(new AcademicClassRepository(db)),
                new AcademicSessionManager(new AcademicSessionRepository(db)),
                new AcademicSectionManager(new AcademicSectionRepository(db)),
                new ReligionManager(new ReligionRepository(db)),
                new GenderManager(new GenderRepository(db)),
                new NationalityManager(new NationalityRepository(db)),
                new BloodGroupManager(new BloodGroupRepository(db)),
                new DivisionManager(new DivisionRepository(db)),
                new DistrictManager(new DistrictRepository(db)),
                new UpazilaManager(new UpazilaRepository(db)),
                new StudentActivateHistManager(new StudentActivateHistRepository(db, studentRepository), studentManager));
        }

        private static readonly string[] FormSections =
        {
            "01. Academic & Enrollment Details", "02. Student Personal Information",
            "03. Parents & Guardian Information", "04. Address & Previous Academic Record",
            "Office use (not on the form)"
        };

        [Fact]
        public void Columns_follow_the_form_section_by_section()
        {
            var layout = _manager.GetTemplateLayout();

            // Sections appear once each, in form order (01, 02, 03, 04, then office-only).
            var order = layout.Select(c => c.Section).Distinct().ToList();
            Assert.Equal(FormSections, order);
            Assert.Equal(layout.Count, layout.Select(c => c.Key).Distinct().Count());

            // Within each block, the boxes come in the form's reading order.
            var keys = layout.Select(c => c.Key).ToList();
            Assert.Equal(new[] { "Session", "AdmissionDate", "Class", "Section", "ClassRoll", "IsResidential" }, keys.Take(6));
            Assert.True(keys.IndexOf("FirstName") < keys.IndexOf("LastName"));
            Assert.True(keys.IndexOf("LastName") < keys.IndexOf("NameBangla"));
            Assert.True(keys.IndexOf("NameBangla") < keys.IndexOf("DOB"));
            Assert.True(keys.IndexOf("FatherName") < keys.IndexOf("MotherName"));
            Assert.True(keys.IndexOf("MotherName") < keys.IndexOf("GuardianPhone"));
            Assert.True(keys.IndexOf("PresentArea") < keys.IndexOf("PermanentArea"));
            Assert.True(keys.IndexOf("PermanentArea") < keys.IndexOf("PreviousSchool"));
        }

        [Fact]
        public async Task Workbook_has_the_header_in_form_order_no_sample_student_and_text_phone_cells()
        {
            var bytes = await _manager.BuildTemplateWorkbookAsync();

            using var workbook = new XLWorkbook(new MemoryStream(bytes));
            var sheet = workbook.Worksheets.First();
            Assert.Equal("Students", sheet.Name);
            var header = sheet.Row(1).CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Equal(_manager.GetTemplateColumns(), header);
            Assert.True(sheet.Row(2).IsEmpty());

            int phoneColumn = header.IndexOf("PhoneNo") + 1;
            Assert.Equal("@", sheet.Cell(2, phoneColumn).Style.NumberFormat.Format);
            Assert.True(workbook.Worksheets.Contains("Guide"));

            // An untouched template uploads as "no data rows", never as a fake student.
            var result = await _manager.ParseAndValidateAsync(new MemoryStream(bytes), "template.xlsx");
            Assert.Contains(result.FileIssues, i => i.Message.Contains("no data rows"));
        }

        [Fact]
        public async Task A_row_typed_from_the_form_is_read_as_the_form_means_it()
        {
            var csv = Csv(
                new Dictionary<string, string>
                {
                    ["Session"] = "2026", ["AdmissionDate"] = "05-01-2026", ["Class"] = "Six", ["Section"] = "A",
                    ["ClassRoll"] = "7", ["IsResidential"] = "Residential",
                    ["FirstName"] = "MD. RAHIM", ["LastName"] = "UDDIN", ["DOB"] = "14-03-2012",
                    ["Gender"] = "Male", ["Religion"] = "Islam", ["Nationality"] = "Bangladeshi",
                    ["PhoneNo"] = "01712345678", ["GuardianPhone"] = "01812345678",
                    ["PresentArea"] = "Borodorgahat", ["PresentPO"] = "Borodorgahat",
                    ["PresentUpazila"] = "Pirgacha", ["PresentDistrict"] = "Rangpur",
                    ["PermanentArea"] = "Same as Present",
                });

            var result = await _manager.ParseAndValidateAsync(csv, "brs.csv");

            Assert.Empty(result.FileIssues);
            var row = Assert.Single(result.Rows);
            Assert.True(row.IsValid, string.Join("; ", row.Issues.Select(i => $"{i.Column}: {i.Message}")));
            var s = row.Student;
            Assert.Equal("MD. RAHIM UDDIN", s.Name);
            Assert.Equal(new DateTime(2026, 1, 5), s.AdmissionDate);
            Assert.Equal(new DateTime(2012, 3, 14), s.DOB);
            Assert.True(s.IsResidential);
            Assert.Equal(1, s.PermanentUpazilaId);
            Assert.Equal(1, s.PermanentDistrictId);
            Assert.Equal("Borodorgahat", s.PermanentAddressArea);
        }

        [Fact]
        public async Task An_unknown_student_type_is_an_error_not_a_silent_non_residential()
        {
            var result = await _manager.ParseAndValidateAsync(Csv(ValidRow(("IsResidential", "Hostel"))), "brs.csv");

            var row = Assert.Single(result.Rows);
            Assert.Contains(row.Issues, i => i.Column == "IsResidential");
        }

        [Fact]
        public async Task A_file_in_the_old_layout_with_a_single_Name_column_still_uploads()
        {
            var old = ValidRow();
            old.Remove("FirstName");
            old.Remove("LastName");
            old["Name"] = "Karim Mia";
            old["IsResidential"] = "No";
            old["PermanentUpazila"] = "Pirgacha";
            old["PermanentDistrict"] = "Rangpur";
            old.Remove("PermanentArea");

            var result = await _manager.ParseAndValidateAsync(Csv(old), "old.csv");

            var row = Assert.Single(result.Rows);
            Assert.True(row.IsValid, string.Join("; ", row.Issues.Select(i => $"{i.Column}: {i.Message}")));
            Assert.Equal("Karim Mia", row.Student.Name);
            Assert.False(row.Student.IsResidential);
        }

        [Theory]
        [InlineData("01712345678", "01712345678")]
        [InlineData("1712345678", "01712345678")]          // Excel dropped the leading 0
        [InlineData("01712-345678", "01712345678")]        // as written on the form
        [InlineData("+8801712345678", "01712345678")]
        [InlineData(" 017 1234 5678 ", "01712345678")]
        public async Task Phone_numbers_are_stored_as_11_digits(string typed, string stored)
        {
            var result = await _manager.ParseAndValidateAsync(
                Csv(ValidRow(("PhoneNo", typed), ("GuardianPhone", typed))), "brs.csv");

            var row = Assert.Single(result.Rows);
            Assert.True(row.IsValid, string.Join("; ", row.Issues.Select(i => $"{i.Column}: {i.Message}")));
            Assert.Equal(stored, row.Student.PhoneNo);
            Assert.Equal(stored, row.Student.GuardianPhone);
        }

        [Fact]
        public async Task A_blank_guardian_phone_is_stored_as_no_phone_not_an_empty_text()
        {
            // An empty string broke the student Edit page (it could not be read as a phone number).
            var result = await _manager.ParseAndValidateAsync(Csv(ValidRow(("GuardianPhone", ""))), "brs.csv");

            var row = Assert.Single(result.Rows);
            Assert.True(row.IsValid, string.Join("; ", row.Issues.Select(i => $"{i.Column}: {i.Message}")));
            Assert.Null(row.Student.GuardianPhone);
        }

        [Theory]
        [InlineData("712345678")]       // 9 digits
        [InlineData("2712345678")]      // 10 digits not starting with 1
        [InlineData("0171234567X")]
        public async Task Wrong_phone_numbers_are_still_rejected(string typed)
        {
            var result = await _manager.ParseAndValidateAsync(Csv(ValidRow(("PhoneNo", typed))), "brs.csv");

            Assert.Contains(Assert.Single(result.Rows).Issues, i => i.Column == "PhoneNo");
        }

        private static Dictionary<string, string> ValidRow(params (string Key, string Value)[] overrides)
        {
            var row = new Dictionary<string, string>
            {
                ["Session"] = "2026", ["AdmissionDate"] = "05-01-2026", ["Class"] = "Six", ["ClassRoll"] = "9",
                ["FirstName"] = "RINA", ["LastName"] = "AKTER", ["DOB"] = "01-02-2013",
                ["Gender"] = "Male", ["Religion"] = "Islam", ["Nationality"] = "Bangladeshi",
                ["PhoneNo"] = "01712345678",
                ["PresentUpazila"] = "Pirgacha", ["PresentDistrict"] = "Rangpur",
                ["PermanentArea"] = "Same as Present",
            };
            foreach (var (key, value) in overrides) row[key] = value;
            return row;
        }

        private static Stream Csv(Dictionary<string, string> row)
        {
            // Required header columns must exist even when this row leaves them empty.
            foreach (var required in new[] { "PermanentUpazila", "PermanentDistrict" })
                row.TryAdd(required, "");
            var keys = row.Keys.ToList();
            var text = string.Join(",", keys) + "\n" + string.Join(",", keys.Select(k => row[k])) + "\n";
            return new MemoryStream(Encoding.UTF8.GetBytes(text));
        }
    }
}
