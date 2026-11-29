using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace SMS_App.Localization;

/// <summary>Wires English/Bangla screen text into MVC, Razor views and validation messages.</summary>
public static class LocalizationSetup
{
    public static IServiceCollection AddAppLocalization(this IServiceCollection services, IMvcBuilder mvc)
    {
        services.AddLocalization(o => o.ResourcesPath = "Resources");

        // [Display(Name = "...")] and validation ErrorMessage texts are looked up in the shared table.
        mvc.AddViewLocalization()
           .AddDataAnnotationsLocalization(o =>
               o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

        services.AddOptions<MvcOptions>().Configure<IStringLocalizerFactory>((options, factory) =>
        {
            var localizer = factory.Create(typeof(SharedResource));
            options.ModelMetadataDetailsProviders.Add(new DefaultValidationMessages());
            options.ModelMetadataDetailsProviders.Add(new PropertyNameDisplay(localizer));
            LocalizeBindingMessages(options, localizer);
        });
        return services;
    }

    /// <summary>
    /// Call once, before routing. The formatting culture is captured from the process here, so
    /// dates and numbers keep the format each server already used.
    /// </summary>
    public static IApplicationBuilder UseAppLocalization(this IApplicationBuilder app) =>
        app.UseRequestLocalization(AppLanguages.BuildOptions(CultureInfo.CurrentCulture));

    // Messages the model binder produces itself ("The value 'x' is not valid for Date.").
    private static void LocalizeBindingMessages(MvcOptions options, IStringLocalizer l)
    {
        var p = options.ModelBindingMessageProvider;
        p.SetAttemptedValueIsInvalidAccessor((v, f) => l["The value '{0}' is not valid for {1}.", v, f]);
        p.SetMissingBindRequiredValueAccessor(f => l["A value for the '{0}' parameter or property was not provided.", f]);
        p.SetMissingKeyOrValueAccessor(() => l["A value is required."]);
        p.SetMissingRequestBodyRequiredValueAccessor(() => l["A non-empty request body is required."]);
        p.SetNonPropertyAttemptedValueIsInvalidAccessor(v => l["The value '{0}' is not valid.", v]);
        p.SetNonPropertyUnknownValueIsInvalidAccessor(() => l["The supplied value is invalid."]);
        p.SetNonPropertyValueMustBeANumberAccessor(() => l["The field must be a number."]);
        p.SetUnknownValueIsInvalidAccessor(f => l["The supplied value is invalid for {0}.", f]);
        p.SetValueIsInvalidAccessor(v => l["The value '{0}' is invalid.", v]);
        p.SetValueMustBeANumberAccessor(f => l["The field {0} must be a number.", f]);
        p.SetValueMustNotBeNullAccessor(v => l["The value '{0}' is invalid.", v]);
    }

    /// <summary>
    /// Attributes without an ErrorMessage use framework resource strings that the data-annotations
    /// localizer never sees. Giving them their (identical) English template makes them translatable;
    /// English output is unchanged.
    /// </summary>
    public sealed class DefaultValidationMessages : IValidationMetadataProvider
    {
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            foreach (var item in context.ValidationMetadata.ValidatorMetadata)
            {
                if (item is not ValidationAttribute a || a.ErrorMessage != null || a.ErrorMessageResourceName != null)
                    continue;

                var template = a switch
                {
                    RequiredAttribute => "The {0} field is required.",
                    StringLengthAttribute s when s.MinimumLength > 0 => "The field {0} must be a string with a minimum length of {2} and a maximum length of {1}.",
                    StringLengthAttribute => "The field {0} must be a string with a maximum length of {1}.",
                    MaxLengthAttribute => "The field {0} must be a string or array type with a maximum length of '{1}'.",
                    MinLengthAttribute => "The field {0} must be a string or array type with a minimum length of '{1}'.",
                    RangeAttribute => "The field {0} must be between {1} and {2}.",
                    EmailAddressAttribute => "The {0} field is not a valid e-mail address.",
                    PhoneAttribute => "The {0} field is not a valid phone number.",
                    UrlAttribute => "The {0} field is not a valid fully-qualified http, https, or ftp URL.",
                    CompareAttribute => "'{0}' and '{1}' do not match.",
                    RegularExpressionAttribute => "The field {0} must match the regular expression '{1}'.",
                    _ => null
                };
                if (template != null)
                    a.ErrorMessage = template;
            }
        }
    }

    /// <summary>
    /// A property without [Display] is labelled with its own name ("Description", "Status").
    /// Look that name up too, so common labels translate; untranslated names read as before.
    /// </summary>
    public sealed class PropertyNameDisplay : IDisplayMetadataProvider
    {
        private readonly IStringLocalizer _localizer;
        public PropertyNameDisplay(IStringLocalizer localizer) => _localizer = localizer;

        public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
        {
            if (context.Key.MetadataKind != ModelMetadataKind.Property || context.DisplayMetadata.DisplayName != null)
                return;
            var name = context.Key.Name;
            context.DisplayMetadata.DisplayName = () => _localizer[name].Value;
        }
    }
}
