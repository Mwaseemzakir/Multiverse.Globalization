#if NET6_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Countries;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.Serialization;

/// <summary>
/// System.Text.Json support: each type is written as its canonical code — <c>"PK"</c>,
/// <c>"EUR"</c>, <c>"en"</c> — and read back from any identifier the type's lookup accepts.
/// The types also work as dictionary keys.
/// <para>
/// Converters are opt-in, so existing code that serialises whole objects is unaffected:
/// call <see cref="MultiverseJsonExtensions.AddMultiverseConverters"/> on your options.
/// </para>
/// </summary>
public abstract class CodeJsonConverter<T> : JsonConverter<T> where T : class
{
    private readonly Func<string, T?> _parse;
    private readonly Func<T, string> _format;
    private readonly bool _echoInput;

    private protected CodeJsonConverter(Func<string, T?> parse, Func<T, string> format, bool echoInput = true)
    {
        _parse = parse;
        _format = format;
        _echoInput = echoInput;
    }

    /// <inheritdoc/>
    public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected a string for {typeof(T).Name}, got {reader.TokenType}.");

        return ParseOrThrow(reader.GetString());
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        => writer.WriteStringValue(_format(value));

    /// <inheritdoc/>
    public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => ParseOrThrow(reader.GetString());

    /// <inheritdoc/>
    public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        => writer.WritePropertyName(_format(value));

    private T ParseOrThrow(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new JsonException($"An empty string is not a valid {typeof(T).Name}.");

        // ASP.NET Core returns converter messages to the client in its 400 response, so the input
        // is shortened and stripped of control characters — or left out for account numbers.
        return _parse(text!) ?? throw new JsonException(_echoInput
            ? $"'{InputText.ForMessage(text)}' is not a valid {typeof(T).Name}."
            : $"The value is not a valid {typeof(T).Name}.");
    }
}

/// <summary>Writes a <see cref="Country"/> as its alpha-2 code; reads any code, name, or alias.</summary>
public sealed class CountryJsonConverter() : CodeJsonConverter<Country>(Country.GetCountryOrDefault, c => c.Alpha2Code);

/// <summary>Writes a <see cref="Currency"/> as its ISO 4217 code.</summary>
public sealed class CurrencyJsonConverter() : CodeJsonConverter<Currency>(Currency.GetCurrencyOrDefault, c => c.Code);

/// <summary>Writes a <see cref="Language"/> as its ISO 639-1 code, or 639-2 where it has none.</summary>
public sealed class LanguageJsonConverter() : CodeJsonConverter<Language>(Language.GetLanguageOrDefault, l => l.ShortestCode);

/// <summary>Writes an <see cref="Iban"/> in electronic format; reads electronic or print format.</summary>
public sealed class IbanJsonConverter() : CodeJsonConverter<Iban>(
    s => Iban.TryParse(s, out var iban) ? iban : null, i => i.Value, echoInput: false);

/// <summary>Writes a <see cref="VatNumber"/> with its prefix, e.g. "DE123456789".</summary>
public sealed class VatNumberJsonConverter() : CodeJsonConverter<VatNumber>(
    s => VatNumber.TryParse(s, out var vat) ? vat : null, v => v.ToString(), echoInput: false);

/// <summary>Registers the Multiverse JSON converters.</summary>
public static class MultiverseJsonExtensions
{
    /// <summary>
    /// Adds converters for <see cref="Country"/>, <see cref="Currency"/>, <see cref="Language"/>,
    /// <see cref="Iban"/>, and <see cref="VatNumber"/> so they serialise as compact codes.
    /// Safe to call more than once.
    /// </summary>
    public static JsonSerializerOptions AddMultiverseConverters(this JsonSerializerOptions options)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));

        AddOnce(options, new CountryJsonConverter());
        AddOnce(options, new CurrencyJsonConverter());
        AddOnce(options, new LanguageJsonConverter());
        AddOnce(options, new IbanJsonConverter());
        AddOnce(options, new VatNumberJsonConverter());
        return options;
    }

    private static void AddOnce(JsonSerializerOptions options, JsonConverter converter)
    {
        foreach (var existing in options.Converters)
            if (existing.GetType() == converter.GetType())
                return;

        options.Converters.Add(converter);
    }
}
#endif
