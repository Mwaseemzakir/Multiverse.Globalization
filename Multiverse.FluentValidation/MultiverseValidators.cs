using System;
using FluentValidation;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Countries;
using Multiverse.Globalization.Currencies;
using Multiverse.Globalization.Languages;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.FluentValidation;

/// <summary>
/// FluentValidation rules backed by Multiverse data.
/// <code>
/// RuleFor(x => x.Country).NotEmpty().IsCountryCode();
/// RuleFor(x => x.PostalCode).IsPostalCodeFor(x => x.Country);
/// RuleFor(x => x.Phone).IsPhoneNumberFor(x => x.Country);
/// RuleFor(x => x.Iban).IsIban();
/// </code>
/// Null and empty values pass every rule — chain <c>NotEmpty()</c> where a value is required.
/// Rules that depend on a country skip the check while the country is empty or unrecognised,
/// leaving that error to the country's own rule.
/// </summary>
public static class MultiverseValidators
{
    /// <summary>The value must be a current ISO 3166-1 alpha-2 country code.</summary>
    public static IRuleBuilderOptions<T, string> IsCountryCode<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(value => IsBlank(value) || IsAlpha2(value!))
            .WithErrorCode("CountryCode")
            .WithMessage("'{PropertyName}' must be a valid ISO 3166-1 alpha-2 country code.");

    /// <summary>The value must be an ISO 4217 currency code.</summary>
    public static IRuleBuilderOptions<T, string> IsCurrencyCode<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(value => IsBlank(value) ||
                (Currency.GetCurrencyOrDefault(value!.Trim()) is { } c && string.Equals(c.Code, value.Trim(), StringComparison.OrdinalIgnoreCase)))
            .WithErrorCode("CurrencyCode")
            .WithMessage("'{PropertyName}' must be a valid ISO 4217 currency code.");

    /// <summary>The value must be an ISO 639-1 or ISO 639-2 language code.</summary>
    public static IRuleBuilderOptions<T, string> IsLanguageCode<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(value => IsBlank(value) ||
                (Language.GetLanguageOrDefault(value!.Trim()) is { } l &&
                 (string.Equals(l.Alpha2Code, value.Trim(), StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(l.Alpha3BibliographicCode, value.Trim(), StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(l.Alpha3TerminologyCode, value.Trim(), StringComparison.OrdinalIgnoreCase))))
            .WithErrorCode("LanguageCode")
            .WithMessage("'{PropertyName}' must be a valid ISO 639 language code.");

    /// <summary>The value must be a valid postal code for the country selected by <paramref name="country"/>.</summary>
    /// <param name="rule">The rule being built.</param>
    /// <param name="country">Selects the country code (or name) from the object being validated.</param>
    public static IRuleBuilderOptions<T, string> IsPostalCodeFor<T>(this IRuleBuilder<T, string> rule, Func<T, string?> country)
        => rule.Must((root, value) => IsBlank(value) || Check(country(root), c => c.Locale is not { } l || l.IsValidPostalCode(value)))
            .WithErrorCode("PostalCode")
            .WithMessage("'{PropertyName}' is not a valid postal code for the selected country.");

    /// <summary>The value must be a plausible phone number for the country selected by <paramref name="country"/>.</summary>
    /// <param name="rule">The rule being built.</param>
    /// <param name="country">Selects the country code (or name) from the object being validated.</param>
    public static IRuleBuilderOptions<T, string> IsPhoneNumberFor<T>(this IRuleBuilder<T, string> rule, Func<T, string?> country)
        => rule.Must((root, value) => IsBlank(value) || Check(country(root), c => c.PhoneFormat is null ? PhoneNumber.IsWellFormed(value) : c.IsValidPhoneNumber(value)))
            .WithErrorCode("PhoneNumber")
            .WithMessage("'{PropertyName}' is not a valid phone number for the selected country.");

    /// <summary>The value must be a valid IBAN (country, length, BBAN structure, mod-97 checksum).</summary>
    public static IRuleBuilderOptions<T, string> IsIban<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(value => IsBlank(value) || Iban.IsValid(value))
            .WithErrorCode("Iban")
            .WithMessage("'{PropertyName}' is not a valid IBAN.");

    /// <summary>The value must be a valid IBAN issued in the country selected by <paramref name="country"/>.</summary>
    /// <param name="rule">The rule being built.</param>
    /// <param name="country">Selects the country code (or name) from the object being validated.</param>
    public static IRuleBuilderOptions<T, string> IsIbanFor<T>(this IRuleBuilder<T, string> rule, Func<T, string?> country)
        => rule.Must((root, value) => IsBlank(value) || Check(country(root), c => c.IsValidIban(value)))
            .WithErrorCode("Iban")
            .WithMessage("'{PropertyName}' is not a valid IBAN for the selected country.");

    /// <summary>The value must be a well-formed VAT number carrying its country prefix, e.g. "DE123456789".</summary>
    public static IRuleBuilderOptions<T, string> IsVatNumber<T>(this IRuleBuilder<T, string> rule)
        => rule.Must(value => IsBlank(value) || VatNumber.IsValid(value))
            .WithErrorCode("VatNumber")
            .WithMessage("'{PropertyName}' is not a valid VAT number.");

    /// <summary>
    /// The value must be a well-formed VAT number for the country selected by
    /// <paramref name="country"/>, with or without its prefix.
    /// </summary>
    /// <param name="rule">The rule being built.</param>
    /// <param name="country">Selects the country code (or name) from the object being validated.</param>
    public static IRuleBuilderOptions<T, string> IsVatNumberFor<T>(this IRuleBuilder<T, string> rule, Func<T, string?> country)
        => rule.Must((root, value) => IsBlank(value) || Check(country(root), c => c.IsValidVatNumber(value)))
            .WithErrorCode("VatNumber")
            .WithMessage("'{PropertyName}' is not a valid VAT number for the selected country.");

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    private static bool IsAlpha2(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 2
               && Country.GetCountryOrDefault(trimmed) is { IsCurrent: true } c
               && string.Equals(c.Alpha2Code, trimmed, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Runs <paramref name="check"/> against the selected country, passing when no country is recognised.</summary>
    private static bool Check(string? countryIdentifier, Func<Country, bool> check)
    {
        if (string.IsNullOrWhiteSpace(countryIdentifier))
            return true;

        var country = Country.GetCountryOrDefault(countryIdentifier!.Trim());
        return country is null || check(country);
    }
}
