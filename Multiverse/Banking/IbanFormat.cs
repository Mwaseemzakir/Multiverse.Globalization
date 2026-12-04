using System.Text;
using System.Text.RegularExpressions;

namespace Multiverse.Globalization.Banking;

/// <summary>
/// The IBAN structure a country registers with SWIFT (ISO 13616): total length and the layout
/// of the Basic Bank Account Number (BBAN) that follows the country code and check digits.
/// </summary>
public sealed class IbanFormat
{
    internal IbanFormat(string countryCode, int length, string bbanStructure)
    {
        CountryCode = countryCode;
        Length = length;
        BbanStructure = bbanStructure;
        BbanPattern = new Regex(ToPattern(bbanStructure), RegexOptions.CultureInvariant);
    }

    /// <summary>ISO 3166-1 alpha-2 code the IBAN starts with, e.g. "DE".</summary>
    public string CountryCode { get; }

    /// <summary>Total IBAN length in characters, including country code and check digits, e.g. 22 for Germany.</summary>
    public int Length { get; }

    /// <summary>
    /// BBAN layout in SWIFT registry notation, e.g. "8!n10!n" for Germany: eight digits (bank
    /// code) then ten digits (account number). <c>n</c> = digits, <c>a</c> = upper-case letters,
    /// <c>c</c> = letters or digits; <c>!</c> marks a fixed length.
    /// </summary>
    public string BbanStructure { get; }

    /// <summary>Length of the BBAN — <see cref="Length"/> minus the four-character prefix.</summary>
    public int BbanLength => Length - 4;

    internal Regex BbanPattern { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{CountryCode}: {Length} chars, BBAN {BbanStructure}";

    /// <summary>Translates "4!a6!n8!n" into "^[A-Z]{4}[0-9]{6}[0-9]{8}$".</summary>
    private static string ToPattern(string structure)
    {
        var pattern = new StringBuilder("^");
        var matches = Regex.Matches(structure, @"(\d+)(!?)([nac])");

        foreach (Match match in matches)
        {
            var count = match.Groups[1].Value;
            var exact = match.Groups[2].Value == "!";
            var charClass = match.Groups[3].Value switch
            {
                "n" => "[0-9]",
                "a" => "[A-Z]",
                _ => "[A-Z0-9]"
            };

            pattern.Append(charClass).Append(exact ? $"{{{count}}}" : $"{{1,{count}}}");
        }

        return pattern.Append('$').ToString();
    }
}
