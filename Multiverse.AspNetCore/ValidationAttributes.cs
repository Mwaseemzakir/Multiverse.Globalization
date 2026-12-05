using System;
using System.ComponentModel.DataAnnotations;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Countries;
using Multiverse.Globalization.Currencies;
using Multiverse.Globalization.Languages;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.AspNetCore;

/// <summary>Which country identifiers <see cref="ValidCountryAttribute"/> accepts.</summary>
public enum CountryCodeFormat
{
    /// <summary>Alpha-2, alpha-3, numeric code, name, or alias.</summary>
    Any,

    /// <summary>ISO 3166-1 alpha-2 only, e.g. "PK".</summary>
    Alpha2,

    /// <summary>ISO 3166-1 alpha-3 only, e.g. "PAK".</summary>
    Alpha3
}

/// <summary>
/// Validates that a string (or <see cref="Country"/>) identifies a current ISO 3166-1 country.
/// Null and empty values pass — combine with <see cref="RequiredAttribute"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidCountryAttribute : ValidationAttribute
{
    /// <summary>Creates the attribute.</summary>
    public ValidCountryAttribute() : base("The {0} field must be a valid country code.")
    {
    }

    /// <summary>The identifier forms accepted. Defaults to <see cref="CountryCodeFormat.Alpha2"/>.</summary>
    public CountryCodeFormat Format { get; set; } = CountryCodeFormat.Alpha2;

    /// <summary>Whether the formerly assigned Netherlands Antilles (AN) record is accepted. Defaults to false.</summary>
    public bool AllowLegacy { get; set; }

    /// <inheritdoc/>
    public override bool IsValid(object? value)
    {
        switch (value)
        {
            case null:
                return true;
            case Country country:
                return Accept(country);
            case string text when string.IsNullOrWhiteSpace(text):
                return true;
            case string text:
                var trimmed = text.Trim();
                var match = Country.GetCountryOrDefault(trimmed);

                if (match is null || !Accept(match))
                    return false;

                return Format switch
                {
                    CountryCodeFormat.Alpha2 => string.Equals(trimmed, match.Alpha2Code, StringComparison.OrdinalIgnoreCase),
                    CountryCodeFormat.Alpha3 => string.Equals(trimmed, match.Alpha3Code, StringComparison.OrdinalIgnoreCase),
                    _ => true
                };
            default:
                return false;
        }
    }

    private bool Accept(Country country)
        => country.Alpha2Code.Length == 2 && (country.IsCurrent || AllowLegacy);
}

/// <summary>
/// Validates that a string (or <see cref="Currency"/>) is an ISO 4217 currency code.
/// Null and empty values pass.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidCurrencyAttribute : ValidationAttribute
{
    /// <summary>Creates the attribute.</summary>
    public ValidCurrencyAttribute() : base("The {0} field must be a valid ISO 4217 currency code.")
    {
    }

    /// <inheritdoc/>
    public override bool IsValid(object? value) => value switch
    {
        null => true,
        Currency currency => currency.Code.Length == 3, // not the empty None sentinel
        string text when string.IsNullOrWhiteSpace(text) => true,
        string text => text.Trim().Length == 3 && Currency.GetCurrencyOrDefault(text.Trim()) is { } c
                       && string.Equals(c.Code, text.Trim(), StringComparison.OrdinalIgnoreCase),
        _ => false
    };
}

/// <summary>
/// Validates that a string (or <see cref="Language"/>) is an ISO 639-1 or 639-2 language code.
/// Null and empty values pass.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidLanguageAttribute : ValidationAttribute
{
    /// <summary>Creates the attribute.</summary>
    public ValidLanguageAttribute() : base("The {0} field must be a valid ISO 639 language code.")
    {
    }

    /// <inheritdoc/>
    public override bool IsValid(object? value) => value switch
    {
        null => true,
        Language language => language.Alpha3Code.Length > 0, // not the empty None sentinel
        string text when string.IsNullOrWhiteSpace(text) => true,
        string text => Language.GetLanguageOrDefault(text.Trim()) is { } l
                       && (string.Equals(l.Alpha2Code, text.Trim(), StringComparison.OrdinalIgnoreCase)
                           || string.Equals(l.Alpha3BibliographicCode, text.Trim(), StringComparison.OrdinalIgnoreCase)
                           || string.Equals(l.Alpha3TerminologyCode, text.Trim(), StringComparison.OrdinalIgnoreCase)),
        _ => false
    };
}

/// <summary>
/// Base for validators that depend on a country chosen elsewhere on the same model, such as a
/// postal code validated against the selected shipping country.
/// <para>
/// When the country property is empty or unrecognised the value is not checked — the country
/// field's own validation reports that problem, and a second error here would only add noise.
/// </para>
/// </summary>
public abstract class CountryDependentValidationAttribute : ValidationAttribute
{
    private protected CountryDependentValidationAttribute(string? countryProperty, string errorMessage)
        : base(errorMessage)
    {
        CountryProperty = countryProperty;
    }

    /// <summary>
    /// Name of the property holding the country — a string code or a <see cref="Country"/>.
    /// </summary>
    public string? CountryProperty { get; }

    /// <inheritdoc/>
    public override bool RequiresValidationContext => CountryProperty is not null;

    /// <inheritdoc/>
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || (value is string s && string.IsNullOrWhiteSpace(s)))
            return ValidationResult.Success;

        if (value is not string text)
            return Fail(validationContext);

        Country? country = null;

        // The inherited IsValid(object) overload passes a null context on some runtimes, so
        // there is no object to read the country from; the country check is skipped.
        if (CountryProperty is not null && validationContext is null)
            return ValidationResult.Success;

        if (CountryProperty is not null)
        {
            var property = validationContext!.ObjectType.GetProperty(CountryProperty)
                ?? throw new InvalidOperationException(
                    $"{GetType().Name} on '{validationContext.MemberName}' refers to unknown property '{CountryProperty}' on {validationContext.ObjectType.Name}.");

            country = property.GetValue(validationContext.ObjectInstance) switch
            {
                Country c => c,
                string code when !string.IsNullOrWhiteSpace(code) => Country.GetCountryOrDefault(code.Trim()),
                _ => null
            };

            if (country is null)
                return ValidationResult.Success;
        }

        return IsValidFor(text.Trim(), country) ? ValidationResult.Success : Fail(validationContext);
    }

    /// <summary>Validates <paramref name="value"/>; <paramref name="country"/> is null when no country property is set.</summary>
    private protected abstract bool IsValidFor(string value, Country? country);

    private ValidationResult Fail(ValidationContext? context)
        => context is null
            ? new(FormatErrorMessage(string.Empty))
            : new(FormatErrorMessage(context.DisplayName),
                context.MemberName is null ? null : [context.MemberName]);
}

/// <summary>
/// Validates a postal code against the format of the country in <c>CountryProperty</c>.
/// <code>
/// public string Country { get; set; }
/// [ValidPostalCode(nameof(Country))] public string PostalCode { get; set; }
/// </code>
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class ValidPostalCodeAttribute(string countryProperty)
    : CountryDependentValidationAttribute(countryProperty, "The {0} field is not a valid postal code for the selected country.")
{
    private protected override bool IsValidFor(string value, Country? country)
        => country!.Locale is not { } locale || locale.IsValidPostalCode(value);
}

/// <summary>
/// Validates a phone number against the numbering plan of the country in <c>CountryProperty</c>.
/// Countries with no numbering plan on record (Antarctica, Pitcairn, ...) get the generic
/// <see cref="PhoneNumber.IsWellFormed"/> check rather than none at all.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class ValidPhoneNumberAttribute(string countryProperty)
    : CountryDependentValidationAttribute(countryProperty, "The {0} field is not a valid phone number for the selected country.")
{
    private protected override bool IsValidFor(string value, Country? country)
        => country!.PhoneFormat is null
            ? PhoneNumber.IsWellFormed(value) // no numbering plan on record: still refuse text and markup
            : country.IsValidPhoneNumber(value);
}

/// <summary>
/// Validates an IBAN (country, length, BBAN structure, mod-97 checksum). With a
/// <c>CountryProperty</c>, the IBAN must also belong to that country.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidIbanAttribute(string? countryProperty = null)
    : CountryDependentValidationAttribute(countryProperty, "The {0} field is not a valid IBAN.")
{
    private protected override bool IsValidFor(string value, Country? country)
        => country is null ? Iban.IsValid(value) : country.IsValidIban(value);
}

/// <summary>
/// Validates a VAT number's format. Without a <c>CountryProperty</c> the number must carry its
/// prefix ("DE123456789"); with one, the prefix is optional.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidVatNumberAttribute(string? countryProperty = null)
    : CountryDependentValidationAttribute(countryProperty, "The {0} field is not a valid VAT number.")
{
    private protected override bool IsValidFor(string value, Country? country)
        => country is null ? VatNumber.IsValid(value) : country.IsValidVatNumber(value);
}
