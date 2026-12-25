using SMS.Entities;
using SMS_App.Utilities.Reports;
using Xunit;

namespace SMS.Tests.Reports
{
    /// <summary>English (default) and Bangla admit cards.</summary>
    public class AdmitCardTextTests
    {
        private static readonly AdmitCardText Bn = AdmitCardText.Bangla;
        private static readonly AdmitCardText En = AdmitCardText.English;

        [Theory]
        [InlineData(null, AdmitCardLanguage.English)]
        [InlineData("", AdmitCardLanguage.English)]
        [InlineData("en", AdmitCardLanguage.English)]
        [InlineData("fr", AdmitCardLanguage.English)]
        [InlineData("bn", AdmitCardLanguage.Bangla)]
        [InlineData(" BN ", AdmitCardLanguage.Bangla)]
        [InlineData("bangla", AdmitCardLanguage.Bangla)]
        public void English_is_the_default(string value, AdmitCardLanguage expected) => Assert.Equal(expected, AdmitCardText.Parse(value));

        [Theory]
        [InlineData("Regular")]
        [InlineData("SemiBold")]
        [InlineData("Bold")]
        public void Bangla_font_is_embedded_in_the_app(string weight)
        {
            // Servers (the Linux VPS especially) have no Bangla font installed; the PDF relies on this one.
            using var stream = typeof(ReportFonts).Assembly.GetManifestResourceStream($"SMS_App.Fonts.NotoSansBengali-{weight}.ttf");
            Assert.NotNull(stream);
            Assert.True(stream.Length > 50_000);
        }

        [Fact]
        public void English_card_keeps_every_value_as_stored()
        {
            Assert.Equal("ADMIT CARD", En.Title);
            Assert.Equal("Male", En.Value("Male"));
            Assert.Equal("2706001", En.Digits("2706001"));
            Assert.Equal("Rahim", En.Name("Rahim", "রহিম"));
        }

        [Theory]
        [InlineData("Male", "ছেলে")]
        [InlineData(" female ", "মেয়ে")]
        [InlineData("Cristian", "খ্রিস্টান")]
        [InlineData("Islam", "ইসলাম")]
        [InlineData("0ne", "প্রথম")]
        [InlineData("Seven", "সপ্তম")]
        [InlineData("Controller of Examinations", "পরীক্ষা নিয়ন্ত্রক")]
        [InlineData("SSC 2027", "SSC ২০২৭")]
        [InlineData("A", "A")]
        public void Bangla_card_translates_known_values_and_digits(string value, string expected) => Assert.Equal(expected, Bn.Value(value));

        [Fact]
        public void Bangla_card_uses_bangla_digits_and_names_when_filled()
        {
            Assert.Equal("প্রবেশপত্র", Bn.Title);
            Assert.Equal("আসন বিন্যাস", Bn.SeatPlan);
            Assert.Equal("SEAT PLAN", En.SeatPlan);
            Assert.Equal("২০২৭০৬০০১০", Bn.Digits("2027060010"));
            Assert.Equal("রহিম", Bn.Name("Rahim", " রহিম "));
            Assert.Equal("Rahim", Bn.Name("Rahim", "  "));
            Assert.Equal("জামিয়া", Bn.InstituteName(new Institute { Name = "Jamia", NameBangla = "জামিয়া" }));
            Assert.Equal("Jamia", Bn.InstituteName(new Institute { Name = "Jamia" }));
        }
    }
}
