namespace Multiverse.Globalization.Countries;

/// <summary>
/// A phone number that has been parsed against a country's <see cref="PhoneFormat"/>,
/// holding the subscriber digits separately from the country calling code so the number
/// can be re-rendered in national or international form.
/// </summary>
/// <remarks>
/// Parsing validates the digit count against the country's known number lengths. It does not
/// verify that the number is assigned, reachable, or of a particular line type — for carrier-level
/// validation you still want a lookup service.
/// </remarks>
public sealed class PhoneNumber
{
    internal PhoneNumber(Country country, string nationalNumber)
    {
        Country = country ?? throw new ArgumentNullException(nameof(country));
        NationalNumber = nationalNumber ?? throw new ArgumentNullException(nameof(nationalNumber));
    }

    /// <summary>The country this number was parsed against.</summary>
    public Country Country { get; }

    /// <summary>
    /// The national (subscriber) number, digits only — no country calling code and no trunk prefix.
    /// </summary>
    public string NationalNumber { get; }

    /// <summary>Country calling code including the leading plus, e.g. "+92".</summary>
    public string CallingCode => Country.CallingCode;

    /// <summary>
    /// Renders the number in E.164 form, e.g. "+923001234567" — the form to store in a database
    /// and to hand to SMS and telephony providers.
    /// </summary>
    public string ToE164() => CallingCode + NationalNumber;

    /// <summary>
    /// Renders the number as dialled domestically, prepending the country's trunk prefix
    /// where it has one, e.g. "03001234567" for Pakistan or "3125551234" for the US.
    /// </summary>
    public string ToNational()
    {
        var trunkPrefix = Country.PhoneFormat?.TrunkPrefix ?? string.Empty;
        return trunkPrefix + NationalNumber;
    }

    /// <summary>
    /// Renders the number in readable international form with the calling code separated,
    /// e.g. "+92 3001234567".
    /// </summary>
    public string ToInternational() => CallingCode + " " + NationalNumber;

    /// <inheritdoc/>
    public override string ToString() => ToE164();

    /// <inheritdoc/>
    public override bool Equals(object? obj) =>
        obj is PhoneNumber other &&
        NationalNumber == other.NationalNumber &&
        CallingCode == other.CallingCode;

    /// <inheritdoc/>
    public override int GetHashCode() => ToE164().GetHashCode();

    // ── Input shape ─────────────────────────────────────────────────

    /// <summary>Longest input accepted, separators included; E.164 allows at most 15 digits.</summary>
    internal const int MaxInputLength = 64;

    private const int MinE164Digits = 4;
    private const int MaxE164Digits = 15;

    /// <summary>
    /// Checks the country-independent shape of a phone number: digits, an optional leading "+",
    /// and only the separators people actually type — spaces, hyphens, dots, slashes, and
    /// parentheses — with 4 to 15 digits in all (the E.164 limit). Use it where no country
    /// numbering plan is known; <see cref="Country.IsValidPhoneNumber"/> is stricter.
    /// </summary>
    public static bool IsWellFormed(string? input)
        => TryExtractDigits(input, out var digits, out _) &&
           digits.Length >= MinE164Digits && digits.Length <= MaxE164Digits;

    /// <summary>
    /// Pulls the digits out of a phone number as typed. Fails on anything other than digits,
    /// the accepted separators, and a single leading "+": text, markup, or a second number
    /// hidden in the input is rejected rather than silently stripped.
    /// </summary>
    internal static bool TryExtractDigits(string? input, out string digits, out bool hasPlus)
    {
        digits = string.Empty;
        hasPlus = false;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input!.Trim();

        if (trimmed.Length > MaxInputLength)
            return false;

        var builder = new System.Text.StringBuilder(trimmed.Length);

        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];

            if (c >= '0' && c <= '9')
                builder.Append(c);
            else if (c == '+' && i == 0)
                hasPlus = true;
            else if (!IsSeparator(c))
                return false;
        }

        digits = builder.ToString();
        return digits.Length > 0;
    }

    private static bool IsSeparator(char c)
        => c is ' ' or '\t' or '\u00A0' or '-' or '.' or '/' or '(' or ')';
}
