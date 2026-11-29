using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SMS_App;
using SMS_App.Configurations;
using SMS_App.Controllers;
using SMS_App.Localization;
using SMS_App.ViewModels.ModuleSubModuleVM;
using Xunit;

namespace SMS.Tests.Localization
{
    /// <summary>English / Bangla screen text: only the UI language changes, never how data is formatted.</summary>
    public class BanglaLocalizationTests
    {
        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SMS_App", "SiteMap.Config")))
                dir = dir.Parent;
            Assert.NotNull(dir);
            return dir.FullName;
        }

        private static Dictionary<string, string> BanglaTable() =>
            XDocument.Load(Path.Combine(RepoRoot(), "SMS_App", "Resources", "SharedResource.bn.resx"))
                .Root.Elements("data")
                .ToDictionary(d => (string)d.Attribute("name"), d => (string)d.Element("value"));

        private static IStringLocalizer RealLocalizer() =>
            new ResourceManagerStringLocalizerFactory(
                    Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)
                .Create(typeof(SharedResource));

        private static T WithUiCulture<T>(string culture, Func<T> action)
        {
            var before = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            try { return action(); }
            finally { CultureInfo.CurrentUICulture = before; }
        }

        [Fact]
        public void The_compiled_table_answers_in_Bangla_and_falls_back_to_English()
        {
            var l = RealLocalizer();

            Assert.Equal("ড্যাশবোর্ড", WithUiCulture("bn", () => l["Dashboard"].Value));
            Assert.Equal("Dashboard", WithUiCulture("en", () => l["Dashboard"].Value));
            // A text nobody translated is shown as written.
            Assert.Equal("Room 105", WithUiCulture("bn", () => l["Room 105"].Value));
            Assert.Equal("{0} আবশ্যক।", WithUiCulture("bn", () => l["The {0} field is required."].Value));
        }

        [Fact]
        public void Translations_never_add_a_placeholder_the_English_does_not_have()
        {
            // string.Format with the English argument count must never throw at runtime.
            foreach (var (key, value) in BanglaTable())
            {
                var keyArgs = Regex.Matches(key, @"\{(\d+)\}").Select(m => int.Parse(m.Groups[1].Value)).ToList();
                var args = Enumerable.Range(0, keyArgs.Count == 0 ? 0 : keyArgs.Max() + 1).Select(i => (object)("a" + i)).ToArray();
                var ex = Record.Exception(() => string.Format(value, args));
                Assert.True(ex == null, $"\"{key}\" -> \"{value}\": {ex?.Message}");
            }
        }

        [Fact]
        public void Every_menu_label_has_a_Bangla_translation()
        {
            var table = BanglaTable();
            var siteMap = SiteMapLoader.Load(Path.Combine(RepoRoot(), "SMS_App", "SiteMap.Config"));
            var labels = siteMap.Modules.Select(m => m.DisplayName)
                .Concat(siteMap.Modules.SelectMany(m => m.Submodules).Select(s => s.DisplayName))
                .Concat(siteMap.Modules.SelectMany(m => m.Submodules).SelectMany(s => s.Items).Select(i => i.DisplayName))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();

            var missing = labels.Where(n => !table.ContainsKey(n)).ToList();
            Assert.True(missing.Count == 0,
                "Add these SiteMap.Config labels to SMS_App/Resources/SharedResource.bn.resx: " + string.Join(", ", missing));
        }

        private static async Task<(CultureInfo Culture, CultureInfo UiCulture)> RunRequestAsync(Action<HttpContext> setup)
        {
            var format = new CultureInfo("en-GB");
            CultureInfo seenCulture = null, seenUi = null;
            var middleware = new RequestLocalizationMiddleware(_ =>
            {
                seenCulture = CultureInfo.CurrentCulture;
                seenUi = CultureInfo.CurrentUICulture;
                return Task.CompletedTask;
            }, Options.Create(AppLanguages.BuildOptions(format)), NullLoggerFactory.Instance);

            var context = new DefaultHttpContext();
            setup(context);
            await middleware.Invoke(context);
            return (seenCulture, seenUi);
        }

        [Fact]
        public async Task Bangla_changes_only_the_screen_language_not_date_or_number_formats()
        {
            var (culture, ui) = await RunRequestAsync(c =>
                c.Request.Headers.Cookie = $"{AppLanguages.CookieName}={Uri.EscapeDataString(AppLanguages.CookieValue("bn"))}");

            Assert.Equal("bn", ui.Name);
            Assert.Equal("en-GB", culture.Name);
        }

        [Fact]
        public async Task Without_a_choice_the_screen_stays_English_even_for_a_Bangla_browser()
        {
            var (culture, ui) = await RunRequestAsync(c => c.Request.Headers.AcceptLanguage = "bn-BD,bn;q=0.9");

            Assert.Equal("en", ui.Name);
            Assert.Equal("en-GB", culture.Name);
        }

        private static LanguageController Controller(DefaultHttpContext http)
        {
            var actionContext = new ActionContext(http, new RouteData(), new Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor());
            return new LanguageController
            {
                ControllerContext = new ControllerContext(actionContext),
                Url = new UrlHelper(actionContext)
            };
        }

        [Fact]
        public void Choosing_Bangla_sets_the_cookie_and_returns_to_the_same_page()
        {
            var http = new DefaultHttpContext();

            var result = Controller(http).Set("bn", "/Students?page=2");

            Assert.Equal("/Students?page=2", Assert.IsType<LocalRedirectResult>(result).Url);
            var cookie = http.Response.Headers.SetCookie.ToString();
            Assert.StartsWith(AppLanguages.CookieName + "=", cookie);
            Assert.Contains(Uri.EscapeDataString("uic=bn"), cookie);
        }

        [Theory]
        [InlineData("https://evil.example/phish")]
        [InlineData("//evil.example")]
        [InlineData(null)]
        public void The_return_address_can_only_be_a_page_of_this_site(string returnUrl)
        {
            var result = Controller(new DefaultHttpContext()).Set("en", returnUrl);

            Assert.Equal("/", Assert.IsType<LocalRedirectResult>(result).Url);
        }

        [Fact]
        public void An_unknown_language_is_ignored()
        {
            var http = new DefaultHttpContext();

            Controller(http).Set("fr", "/");

            Assert.True(Microsoft.Extensions.Primitives.StringValues.IsNullOrEmpty(http.Response.Headers.SetCookie));
        }

        private sealed class Form
        {
            [Required] public string Name { get; set; }
            [Required(ErrorMessage = "Please enter the institute name.")] public string Custom { get; set; }
            [StringLength(5)] public string Short { get; set; }
        }

        [Fact]
        public void Default_validation_messages_become_translatable_but_read_the_same_in_English()
        {
            var attributes = typeof(Form).GetProperties()
                .SelectMany(p => p.GetCustomAttributes<ValidationAttribute>())
                .ToList();
            var context = new ValidationMetadataProviderContext(
                ModelMetadataIdentity.ForType(typeof(Form)), ModelAttributes.GetAttributesForType(typeof(Form)));
            context.ValidationMetadata.ValidatorMetadata.Clear();
            foreach (var a in attributes) context.ValidationMetadata.ValidatorMetadata.Add(a);

            new LocalizationSetup.DefaultValidationMessages().CreateValidationMetadata(context);

            var required = attributes.OfType<RequiredAttribute>().First(a => a.ErrorMessage != "Please enter the institute name.");
            Assert.Equal("The {0} field is required.", required.ErrorMessage);
            Assert.Equal("The Name field is required.", required.FormatErrorMessage("Name"));
            Assert.Contains(attributes.OfType<RequiredAttribute>(), a => a.ErrorMessage == "Please enter the institute name.");
            Assert.Equal("The field Short must be a string with a maximum length of 5.",
                attributes.OfType<StringLengthAttribute>().Single().FormatErrorMessage("Short"));
        }
        private sealed class Plain { public string NIDCard { get; set; } [Display(Name = "Class Name")] public string Name { get; set; } }

        [Fact]
        public void A_field_without_a_Display_name_is_labelled_by_its_translated_property_name()
        {
            var provider = new LocalizationSetup.PropertyNameDisplay(RealLocalizer());
            DisplayMetadataProviderContext Context(string property)
            {
                var info = typeof(Plain).GetProperty(property);
                var context = new DisplayMetadataProviderContext(
                    ModelMetadataIdentity.ForProperty(info, typeof(string), typeof(Plain)),
                    ModelAttributes.GetAttributesForProperty(typeof(Plain), info));
                if (property == nameof(Plain.Name)) context.DisplayMetadata.DisplayName = () => "Class Name";
                provider.CreateDisplayMetadata(context);
                return context;
            }

            var bare = Context(nameof(Plain.NIDCard));
            Assert.Equal("NIDCard", WithUiCulture("en", () => bare.DisplayMetadata.DisplayName()));
            Assert.Equal("এনআইডি কার্ড", WithUiCulture("bn", () => bare.DisplayMetadata.DisplayName()));
            // A [Display] name is left to the data-annotations localizer.
            Assert.Equal("Class Name", WithUiCulture("bn", () => Context(nameof(Plain.Name)).DisplayMetadata.DisplayName()));
        }
    }
}
