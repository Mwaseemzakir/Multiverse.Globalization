using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Countries;
using Multiverse.Globalization.Currencies;
using Multiverse.Globalization.Languages;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.EntityFrameworkCore;

/// <summary>Stores a <see cref="Country"/> as its ISO 3166-1 alpha-2 code, e.g. "PK".</summary>
public sealed class CountryToAlpha2Converter() : ValueConverter<Country, string>(
    country => country.Alpha2Code,
    code => Country.GetCountry(code));

/// <summary>Stores a <see cref="Currency"/> as its ISO 4217 code, e.g. "PKR".</summary>
public sealed class CurrencyToCodeConverter() : ValueConverter<Currency, string>(
    currency => currency.Code,
    code => Currency.GetCurrency(code));

/// <summary>Stores a <see cref="Language"/> as its ISO 639-2 alpha-3 code, e.g. "urd", which every language has.</summary>
public sealed class LanguageToAlpha3Converter() : ValueConverter<Language, string>(
    language => language.Alpha3Code,
    code => Language.GetLanguage(code));

/// <summary>Stores an <see cref="Iban"/> in electronic format, e.g. "DE89370400440532013000".</summary>
public sealed class IbanToStringConverter() : ValueConverter<Iban, string>(
    iban => iban.Value,
    value => Iban.Parse(value));

/// <summary>Stores a <see cref="VatNumber"/> with its prefix, e.g. "DE123456789".</summary>
public sealed class VatNumberToStringConverter() : ValueConverter<VatNumber, string>(
    vat => vat.ToString(),
    value => VatNumber.Parse(value));

/// <summary>Registers the Multiverse value converters as EF Core model conventions.</summary>
public static class ModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Maps every <see cref="Country"/>, <see cref="Currency"/>, <see cref="Language"/>,
    /// <see cref="Iban"/>, and <see cref="VatNumber"/> property in the model to a compact
    /// non-Unicode string column with a matching maximum length. Call from <c>DbContext.ConfigureConventions</c>:
    /// <code>
    /// protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    ///     => builder.AddMultiverseConventions();
    /// </code>
    /// Without this, EF Core would try to map these types as entities.
    /// </summary>
    public static ModelConfigurationBuilder AddMultiverseConventions(this ModelConfigurationBuilder builder)
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));

        builder.Properties<Country>().HaveConversion<CountryToAlpha2Converter>().HaveMaxLength(2).AreUnicode(false);
        builder.Properties<Currency>().HaveConversion<CurrencyToCodeConverter>().HaveMaxLength(3).AreUnicode(false);
        builder.Properties<Language>().HaveConversion<LanguageToAlpha3Converter>().HaveMaxLength(3).AreUnicode(false);
        builder.Properties<Iban>().HaveConversion<IbanToStringConverter>().HaveMaxLength(34).AreUnicode(false);
        builder.Properties<VatNumber>().HaveConversion<VatNumberToStringConverter>().HaveMaxLength(20).AreUnicode(false);
        return builder;
    }
}
