using System.Text;
using System.Text.RegularExpressions;
using Multiverse.Globalization.Countries;

namespace Multiverse.Globalization.Tax;

/// <summary>
/// The format of one VAT-number prefix: "DE" for Germany, "EL" for Greece, "XI" for
/// Northern Ireland.
/// </summary>
public sealed class VatNumberFormat
{
    internal VatNumberFormat(string prefix, string countryCode, string pattern, string example)
    {
        Prefix = prefix;
        CountryCode = countryCode;
        Pattern = pattern;
        Example = example;
        Regex = new Regex(pattern, RegexOptions.CultureInvariant);
    }

    /// <summary>The prefix written before the number, e.g. "DE", "EL", "XI".</summary>
    public string Prefix { get; }

    /// <summary>ISO 3166-1 alpha-2 code of the issuing country, e.g. "GR" for the "EL" prefix.</summary>
    public string CountryCode { get; }

    /// <summary>Regex the number (without its prefix, punctuation removed) must match.</summary>
    public string Pattern { get; }

    /// <summary>A sample number in this format, prefix included, for placeholders and help text.</summary>
    public string Example { get; }

    internal Regex Regex { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Prefix}: {Example}";
}

/// <summary>
/// A VAT identification number that matches its country's published format.
/// <para>
/// Validation is structural. It catches typos and numbers from the wrong country, but cannot
/// tell whether the number is registered; check that with the EU VIES service, HMRC, or the
/// Swiss UID register.
/// </para>
/// </summary>
public sealed class VatNumber : IEquatable<VatNumber>
{
    private VatNumber(VatNumberFormat format, string number)
    {
        Format = format;
        Number = number;
    }

    /// <summary>The format matched, including the prefix and issuing country.</summary>
    public VatNumberFormat Format { get; }

    /// <summary>The prefix, e.g. "DE".</summary>
    public string Prefix => Format.Prefix;

    /// <summary>The number without its prefix, punctuation removed, e.g. "123456789".</summary>
    public string Number { get; }

    /// <summary>ISO 3166-1 alpha-2 code of the issuing country.</summary>
    public string CountryCode => Format.CountryCode;

    /// <summary>The issuing country.</summary>
    public Country Country => Country.GetCountry(CountryCode);

    /// <summary>Whether this number belongs to an EU member state and can be checked in VIES.</summary>
    public bool IsEu => VatNumberHelper.IsEuPrefix(Prefix);

    /// <summary>The full number with its prefix, e.g. "DE123456789".</summary>
    public override string ToString() => Prefix + Number;

    /// <inheritdoc/>
    public bool Equals(VatNumber? other) => other is not null && ToString() == other.ToString();

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as VatNumber);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(ToString());

    // ── Parsing ─────────────────────────────────────────────────────

    /// <summary>
    /// Parses a VAT number that carries its prefix ("DE 123 456 789", "EL123456789",
    /// "CHE-123.456.789 MWST"). Spaces, dots, and hyphens are ignored.
    /// </summary>
    public static bool TryParse(string? input, out VatNumber? vatNumber)
    {
        vatNumber = null;
        var normalized = Normalize(input);

        if (normalized is null || normalized.Length < 3)
            return false;

        var format = VatNumberHelper.GetFormatForPrefix(normalized.Substring(0, 2));

        return format is not null && TryMatch(format, normalized.Substring(2), out vatNumber);
    }

    /// <summary>
    /// Parses a VAT number for a known country, with or without its prefix. A number carrying
    /// another country's prefix is rejected.
    /// </summary>
    /// <param name="input">The number as entered.</param>
    /// <param name="countryCode">ISO 3166-1 alpha-2 code of the expected country, e.g. "GR".</param>
    /// <param name="vatNumber">The parsed number, or null.</param>
    public static bool TryParse(string? input, string countryCode, out VatNumber? vatNumber)
    {
        vatNumber = null;
        var normalized = Normalize(input);

        if (normalized is null || normalized.Length == 0)
            return false;

        var formats = VatNumberHelper.GetFormatsForCountry(countryCode).ToList();

        // The country's own prefix wins: "FR12345678901" is a prefixed French number.
        foreach (var format in formats)
            if (normalized.StartsWith(format.Prefix, StringComparison.Ordinal) &&
                TryMatch(format, normalized.Substring(format.Prefix.Length), out vatNumber))
                return true;

        // Another country's recognised prefix is rejected rather than read as part of a bare
        // body: "DE123456789" is a German number, not a French one with an unusual key. A bare
        // body that genuinely starts with such letters must be written with its own prefix.
        if (normalized.Length >= 2 &&
            VatNumberHelper.GetFormatForPrefix(normalized.Substring(0, 2)) is not null &&
            !formats.Any(f => normalized.StartsWith(f.Prefix, StringComparison.Ordinal)))
            return false;

        foreach (var format in formats)
            if (TryMatch(format, normalized, out vatNumber))
                return true;

        return false;
    }

    /// <summary>Checks whether the input is a well-formed VAT number carrying its prefix.</summary>
    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>Parses a VAT number that carries its prefix.</summary>
    /// <exception cref="FormatException">The input is not a well-formed VAT number.</exception>
    public static VatNumber Parse(string input)
    {
        if (!TryParse(input, out var vatNumber))
            throw new FormatException("The value is not a well-formed VAT number.");

        return vatNumber!;
    }

    private static bool TryMatch(VatNumberFormat format, string number, out VatNumber? vatNumber)
    {
        vatNumber = null;

        if (number.Length == 0)
            return false;

        // The patterns end in "$", which also matches before a trailing newline; requiring the
        // match to span the whole body keeps that newline out of the stored number.
        var match = format.Regex.Match(number);

        if (!match.Success || match.Length != number.Length)
            return false;

        vatNumber = new VatNumber(format, number);
        return true;
    }

    /// <summary>Far longer than any VAT number with its spacing; longer input is rejected unscanned.</summary>
    private const int MaxInputLength = 64;

    private static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input!.Length > MaxInputLength)
            return null;

        var builder = new StringBuilder(input.Length);

        foreach (var c in input)
        {
            if (c == ' ' || c == '.' || c == '-' || c == '\t')
                continue;

            // Upper-casing would fold look-alikes into ASCII (the long s 'ſ' becomes 'S', the
            // dotless 'ı' becomes 'I'), so a number containing anything beyond ASCII is rejected.
            if (c > '\x7E')
                return null;

            builder.Append(char.ToUpperInvariant(c));
        }

        return builder.ToString();
    }
}
