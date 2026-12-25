using System;
using System.Collections.Generic;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using SMS.Entities;
using SMS.Entities.RptModels;
using SMS_App.Utilities.Reports;
using Xunit;

namespace SMS.Tests.Reports
{
    /// <summary>A signer name and a long title from Admin › Institute › Signatures must not push admit cards or mark sheets onto extra pages.</summary>
    public class AdmitCardSignaturePdfTests
    {
        static AdmitCardSignaturePdfTests() => QuestPDF.Settings.License = LicenseType.Community;

        private static readonly string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";

        private static List<RptAdmitCardVM> Cards(int students) =>
            Enumerable.Range(1, students).SelectMany(i => Enumerable.Range(1, 6).Select(s => new RptAdmitCardVM
            {
                StudentId = i, ClassRoll = 2706000 + i, StudentName = "Student " + i, FatherName = "Father", MotherName = "Mother",
                SessionName = "2026", ClassName = "Seven", SectionName = "A", SubjectCode = 100 + s, SubjectName = "Subject " + s,
                ExamTypeName = "Half Yearly", ExamGroupName = "Half Yearly 2026", InstituteName = "Test School", Gender = "Male", Religion = "Islam"
            })).ToList();

        private static int Pages(IDocument doc) => doc.GenerateImages(new ImageGenerationSettings { RasterDpi = 20 }).Count();

        [Theory]
        [InlineData(AdmitCardSheet.Legal)]
        [InlineData(AdmitCardSheet.A4ThreePerPage)]
        public void Signer_name_and_title_keep_the_same_number_of_pages(AdmitCardSheet sheet)
        {
            var institute = new Institute { Name = "Test School" };
            var plain = Pages(new AdmitCardPdfBuilder(institute, Png, Png, Cards(6), sheet));
            var named = Pages(new AdmitCardPdfBuilder(institute, Png, Png, Cards(6), sheet,
                "Principal and Controller of Examinations", "Md. Abdur Rahman Khan"));
            Assert.Equal(plain, named);
        }

        [Theory]
        [InlineData(AdmitCardSheet.Legal)]
        [InlineData(AdmitCardSheet.A4)]
        [InlineData(AdmitCardSheet.A4ThreePerPage)]
        public void Bangla_card_keeps_the_same_number_of_pages(AdmitCardSheet sheet)
        {
            var institute = new Institute { Name = "Test School", NameBangla = "টেস্ট স্কুল অ্যান্ড কলেজ" };
            var names = Enumerable.Range(1, 6).ToDictionary(i => i, i => new StudentBanglaNames("মোঃ আব্দুর রহমান খান " + i, "মোঃ আব্দুল করিম", "মোসাঃ রোকেয়া বেগম"));
            var english = Pages(new AdmitCardPdfBuilder(institute, Png, Png, Cards(6), sheet));
            var bangla = Pages(new AdmitCardPdfBuilder(institute, Png, Png, Cards(6), sheet, null, null, AdmitCardLanguage.Bangla, names));
            Assert.Equal(english, bangla);
        }

        [Theory]
        [InlineData(SeatPlanSheet.Legal)]
        [InlineData(SeatPlanSheet.A4)]
        public void Bangla_seat_plan_keeps_the_same_number_of_pages(SeatPlanSheet sheet)
        {
            var institute = new Institute { Name = "Test School", NameBangla = "টেস্ট স্কুল অ্যান্ড কলেজ" };
            var students = Cards(40);
            var names = Enumerable.Range(1, 40).ToDictionary(i => i, i => new StudentBanglaNames("মোঃ আব্দুর রহমান খান " + i, null, null));
            var english = Pages(new SeatPlanPdfBuilder(institute, students, sheet));
            var bangla = Pages(new SeatPlanPdfBuilder(institute, students, sheet, AdmitCardLanguage.Bangla, names));
            Assert.Equal(english, bangla);
        }
    }
}
