using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Multiverse.Globalization.Serialization;

// TryParse and IParsable<T> let ASP.NET Core minimal APIs and MVC bind route and query values
// directly to these types; the TypeConverter covers configuration binding and older binders.

namespace Multiverse.Globalization.Countries
{
    [TypeConverter(typeof(CountryTypeConverter))]
    public sealed partial class Country
#if NET7_0_OR_GREATER
        : IParsable<Country>
#endif
    {
        /// <summary>
        /// Attempts to find a country by alpha-2, alpha-3, or numeric code, name, or alias.
        /// The same lookup as <see cref="GetCountryOrDefault"/>, in the Try-pattern shape that
        /// framework binders look for.
        /// </summary>
        public static bool TryParse([NotNullWhen(true)] string? s, [NotNullWhen(true)] out Country? result)
        {
            result = s is null ? null : GetCountryOrDefault(s);
            return result is not null;
        }

        /// <summary>Finds a country by code, name, or alias; see <see cref="GetCountry"/>.</summary>
        /// <exception cref="FormatException">No country matches.</exception>
        public static Country Parse(string s, IFormatProvider? provider)
            => TryParse(s, out var result) ? result : throw new FormatException($"'{InputText.ForMessage(s)}' is not a known country.");

        /// <inheritdoc cref="TryParse(string?, out Country?)"/>
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out Country result)
            => TryParse(s, out result!);
    }
}

namespace Multiverse.Globalization.Currencies
{
    [TypeConverter(typeof(CurrencyTypeConverter))]
    public sealed partial class Currency
#if NET7_0_OR_GREATER
        : IParsable<Currency>
#endif
    {
        /// <summary>Attempts to find a currency by ISO 4217 code, numeric code, or name.</summary>
        public static bool TryParse([NotNullWhen(true)] string? s, [NotNullWhen(true)] out Currency? result)
        {
            result = null;

            if (s is null)
                return false;

            var trimmed = s.Trim();

            // ISO 4217 numeric codes ("840", "008") go through the numeric lookup.
            result = trimmed.Length > 0 && trimmed.All(c => c is >= '0' and <= '9') && int.TryParse(trimmed, out var number)
                ? GetCurrencyOrDefault(number)
                : GetCurrencyOrDefault(s);

            // Numeric code 0 maps to the None sentinel, which has no code; it is not a currency a
            // caller can ask for.
            if (ReferenceEquals(result, CurrencyHelper.None))
                result = null;

            return result is not null;
        }

        /// <summary>Finds a currency by code or name.</summary>
        /// <exception cref="FormatException">No currency matches.</exception>
        public static Currency Parse(string s, IFormatProvider? provider)
            => TryParse(s, out var result) ? result : throw new FormatException($"'{InputText.ForMessage(s)}' is not a known currency.");

        /// <inheritdoc cref="TryParse(string?, out Currency?)"/>
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out Currency result)
            => TryParse(s, out result!);
    }
}

namespace Multiverse.Globalization.Languages
{
    [TypeConverter(typeof(LanguageTypeConverter))]
    public sealed partial class Language
#if NET7_0_OR_GREATER
        : IParsable<Language>
#endif
    {
        /// <summary>Attempts to find a language by ISO 639-1 or 639-2 code, or name.</summary>
        public static bool TryParse([NotNullWhen(true)] string? s, [NotNullWhen(true)] out Language? result)
        {
            result = s is null ? null : GetLanguageOrDefault(s);
            return result is not null;
        }

        /// <summary>Finds a language by code or name.</summary>
        /// <exception cref="FormatException">No language matches.</exception>
        public static Language Parse(string s, IFormatProvider? provider)
            => TryParse(s, out var result) ? result : throw new FormatException($"'{InputText.ForMessage(s)}' is not a known language.");

        /// <inheritdoc cref="TryParse(string?, out Language?)"/>
        public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out Language result)
            => TryParse(s, out result!);

        /// <summary>The shortest ISO code for this language: alpha-2 where one exists, otherwise alpha-3.</summary>
        internal string ShortestCode => string.IsNullOrEmpty(Alpha2Code) ? Alpha3Code : Alpha2Code;
    }
}

namespace Multiverse.Globalization.Serialization
{
    /// <summary>
    /// Shared string conversion for the catalog types: parses with the type's lookup and writes
    /// its canonical code.
    /// </summary>
    public abstract class CatalogTypeConverter<T> : TypeConverter where T : class
    {
        private readonly Func<string, T?> _parse;
        private readonly Func<T, string> _format;

        private protected CatalogTypeConverter(Func<string, T?> parse, Func<T, string> format)
        {
            _parse = parse;
            _format = format;
        }

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string text)
            {
                if (string.IsNullOrWhiteSpace(text))
                    return null;

                return _parse(text.Trim()) ?? throw new FormatException($"'{InputText.ForMessage(text)}' is not a known {typeof(T).Name.ToLowerInvariant()}.");
            }

            return base.ConvertFrom(context, culture, value);
        }

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is T item)
                return _format(item);

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>Converts between <see cref="Countries.Country"/> and its alpha-2 code.</summary>
    public sealed class CountryTypeConverter() : CatalogTypeConverter<Countries.Country>(
        Countries.Country.GetCountryOrDefault, c => c.Alpha2Code);

    /// <summary>Converts between <see cref="Currencies.Currency"/> and its ISO 4217 code.</summary>
    public sealed class CurrencyTypeConverter() : CatalogTypeConverter<Currencies.Currency>(
        Currencies.Currency.GetCurrencyOrDefault, c => c.Code);

    /// <summary>Converts between <see cref="Languages.Language"/> and its ISO 639 code.</summary>
    public sealed class LanguageTypeConverter() : CatalogTypeConverter<Languages.Language>(
        Languages.Language.GetLanguageOrDefault, l => l.ShortestCode);
}
