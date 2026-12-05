using System.Text;
using Multiverse.Globalization.Countries;

namespace Multiverse.Globalization.Banking;

/// <summary>Why an IBAN failed validation.</summary>
public enum IbanError
{
    /// <summary>The IBAN is valid.</summary>
    None,

    /// <summary>The input was null or blank.</summary>
    Empty,

    /// <summary>The input contains characters other than letters, digits, and spaces.</summary>
    InvalidCharacters,

    /// <summary>The first two characters are not a country that issues IBANs.</summary>
    UnsupportedCountry,

    /// <summary>The length does not match the country's registered IBAN length.</summary>
    InvalidLength,

    /// <summary>The account part does not follow the country's registered BBAN layout.</summary>
    InvalidStructure,

    /// <summary>The ISO 7064 mod-97 check digits do not match — usually a typo.</summary>
    InvalidChecksum
}

/// <summary>
/// An International Bank Account Number (ISO 13616) that has passed country, length, BBAN
/// structure, and mod-97 checksum validation.
/// <para>
/// Validation is offline: a valid IBAN is well-formed and internally consistent, but this does
/// not prove the account exists.
/// </para>
/// </summary>
public sealed class Iban : IEquatable<Iban>
{
    private Iban(string value, IbanFormat format)
    {
        Value = value;
        Format = format;
    }

    /// <summary>The IBAN in electronic format: upper case, no spaces, e.g. "DE89370400440532013000".</summary>
    public string Value { get; }

    /// <summary>Two-letter country prefix, e.g. "DE".</summary>
    public string CountryCode => Value.Substring(0, 2);

    /// <summary>The two check digits, e.g. "89".</summary>
    public string CheckDigits => Value.Substring(2, 2);

    /// <summary>The Basic Bank Account Number — everything after the check digits.</summary>
    public string Bban => Value.Substring(4);

    /// <summary>The registry entry this IBAN was validated against.</summary>
    public IbanFormat Format { get; }

    /// <summary>The issuing country, or null for a prefix with no ISO 3166-1 record (e.g. "XK").</summary>
    public Country? Country => Countries.Country.GetCountryOrDefault(CountryCode);

    /// <summary>
    /// The IBAN in print format — groups of four separated by spaces, e.g.
    /// "DE89 3704 0044 0532 0130 00" — as it appears on statements and invoices.
    /// </summary>
    public string ToPrintFormat()
    {
        var builder = new StringBuilder(Value.Length + Value.Length / 4);

        for (var i = 0; i < Value.Length; i++)
        {
            if (i > 0 && i % 4 == 0)
                builder.Append(' ');

            builder.Append(Value[i]);
        }

        return builder.ToString();
    }

    /// <summary>Returns the electronic format, <see cref="Value"/>.</summary>
    public override string ToString() => Value;

    /// <inheritdoc/>
    public bool Equals(Iban? other) => other is not null && Value == other.Value;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as Iban);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    // ── Parsing ─────────────────────────────────────────────────────

    /// <summary>
    /// Validates an IBAN and reports the first problem found. Accepts electronic and print
    /// formats ("DE89370400440532013000", "DE89 3704 0044 0532 0130 00") in any letter case,
    /// and an optional leading "IBAN" label.
    /// </summary>
    public static IbanError Validate(string? input) => TryParseCore(input, out _);

    /// <summary>Checks whether the input is a valid IBAN. See <see cref="Validate"/>.</summary>
    public static bool IsValid(string? input) => Validate(input) == IbanError.None;

    /// <summary>Attempts to parse an IBAN. See <see cref="Validate"/> for accepted formats.</summary>
    public static bool TryParse(string? input, out Iban? iban) => TryParseCore(input, out iban) == IbanError.None;

    /// <summary>Parses an IBAN. See <see cref="Validate"/> for accepted formats.</summary>
    /// <exception cref="FormatException">
    /// The input is not a valid IBAN; the message names the reason but never repeats the input,
    /// which is an account number and should not end up in logs.
    /// </exception>
    public static Iban Parse(string input)
    {
        var error = TryParseCore(input, out var iban);

        if (error != IbanError.None)
            throw new FormatException($"The value is not a valid IBAN ({error}).");

        return iban!;
    }

    private const int MaxInputLength = 64;

    private static IbanError TryParseCore(string? input, out Iban? iban)
    {
        iban = null;

        if (string.IsNullOrWhiteSpace(input))
            return IbanError.Empty;

        // The longest IBAN is 34 characters; with print-format spaces and an "IBAN" label it
        // still fits easily. Anything longer is rejected before it is copied or scanned.
        if (input!.Length > MaxInputLength)
            return IbanError.InvalidLength;

        var normalized = Normalize(input!);

        if (normalized is null)
            return IbanError.InvalidCharacters;

        if (normalized.Length < 4 || !char.IsLetter(normalized[0]) || !char.IsLetter(normalized[1]))
            return IbanError.UnsupportedCountry;

        var format = IbanHelper.GetFormat(normalized.Substring(0, 2));

        if (format is null)
            return IbanError.UnsupportedCountry;

        if (normalized.Length != format.Length)
            return IbanError.InvalidLength;

        if (!char.IsDigit(normalized[2]) || !char.IsDigit(normalized[3]))
            return IbanError.InvalidChecksum;

        if (!format.BbanPattern.IsMatch(normalized.Substring(4)))
            return IbanError.InvalidStructure;

        if (Mod97(normalized) != 1)
            return IbanError.InvalidChecksum;

        iban = new Iban(normalized, format);
        return IbanError.None;
    }

    /// <summary>
    /// Upper-cases, strips spaces and an "IBAN" label, and rejects anything that is not an ASCII
    /// letter or digit. Returns null for invalid characters.
    /// </summary>
    private static string? Normalize(string input)
    {
        var builder = new StringBuilder(input.Length);

        foreach (var c in input)
        {
            if (c == ' ' || c == '\t')
                continue;

            var upper = char.ToUpperInvariant(c);

            if (!((upper >= 'A' && upper <= 'Z') || (upper >= '0' && upper <= '9')))
                return null;

            builder.Append(upper);
        }

        var normalized = builder.ToString();

        return normalized.StartsWith("IBAN", StringComparison.Ordinal) && normalized.Length > 4 && char.IsLetter(normalized[4])
            ? normalized.Substring(4)
            : normalized;
    }

    /// <summary>
    /// ISO 7064 MOD 97-10: move the first four characters to the end, map letters to 10–35, and
    /// take the remainder piecewise so no big-integer arithmetic is needed.
    /// </summary>
    private static int Mod97(string iban)
    {
        var remainder = 0;

        for (var i = 0; i < iban.Length; i++)
        {
            var c = iban[(i + 4) % iban.Length];

            if (c >= '0' && c <= '9')
            {
                remainder = (remainder * 10 + (c - '0')) % 97;
            }
            else
            {
                var value = c - 'A' + 10;
                remainder = (remainder * 100 + value) % 97;
            }
        }

        return remainder;
    }
}
