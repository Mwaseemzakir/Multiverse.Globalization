namespace Multiverse.Globalization.Tax;

/// <summary>
/// VAT-number formats for the 27 EU member states (as published for the VIES service), the
/// United Kingdom (including Northern Ireland's "XI" prefix), Switzerland, and Norway.
/// </summary>
public static class VatNumberHelper
{
    private static readonly Dictionary<string, VatNumberFormat> _byPrefix = InitializeFormats();

    private static readonly HashSet<string> _euPrefixes = new(StringComparer.Ordinal)
    {
        "AT", "BE", "BG", "CY", "CZ", "DE", "DK", "EE", "EL", "ES", "FI", "FR", "HR", "HU",
        "IE", "IT", "LT", "LU", "LV", "MT", "NL", "PL", "PT", "RO", "SE", "SI", "SK", "XI"
    };

    /// <summary>All VAT-number formats keyed by prefix ("DE", "EL", "XI", ...).</summary>
    public static IReadOnlyDictionary<string, VatNumberFormat> All => _byPrefix;

    /// <summary>Returns the format for a VAT prefix such as "EL", or null if unknown.</summary>
    public static VatNumberFormat? GetFormatForPrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            return null;

        return _byPrefix.TryGetValue(prefix!.Trim().ToUpperInvariant(), out var format) ? format : null;
    }

    /// <summary>
    /// Returns the primary format for a country's ISO alpha-2 code ("GR" → the "EL" format,
    /// "GB" → the "GB" format), or null if the country is not covered.
    /// </summary>
    public static VatNumberFormat? GetFormatForCountry(string? countryCode)
        => GetFormatsForCountry(countryCode).FirstOrDefault();

    /// <summary>
    /// Whether this prefix belongs to the EU VAT area and can be checked in VIES. Includes
    /// "XI", which Northern Ireland uses for trade in goods with the EU.
    /// </summary>
    public static bool IsEuPrefix(string? prefix)
        => prefix is not null && _euPrefixes.Contains(prefix.ToUpperInvariant());

    internal static IEnumerable<VatNumberFormat> GetFormatsForCountry(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            return [];

        var code = countryCode!.Trim().ToUpperInvariant();

        // The country's own prefix comes first so GetFormatForCountry("GB") returns "GB", not "XI".
        return _byPrefix.Values
            .Where(f => f.CountryCode == code)
            .OrderBy(f => f.Prefix == code ? 0 : 1)
            .ToList();
    }

    private static Dictionary<string, VatNumberFormat> InitializeFormats()
    {
        const string uk = @"^(\d{9}|\d{12}|GD[0-4]\d{2}|HA[5-9]\d{2})$";

        var entries = new (string Prefix, string Country, string Pattern, string Example)[]
        {
            ("AT", "AT", @"^U\d{8}$", "ATU12345678"),
            ("BE", "BE", @"^[01]\d{9}$", "BE0123456789"),
            ("BG", "BG", @"^\d{9,10}$", "BG123456789"),
            ("CY", "CY", @"^\d{8}[A-Z]$", "CY12345678X"),
            ("CZ", "CZ", @"^\d{8,10}$", "CZ12345678"),
            ("DE", "DE", @"^\d{9}$", "DE123456789"),
            ("DK", "DK", @"^\d{8}$", "DK12345678"),
            ("EE", "EE", @"^\d{9}$", "EE123456789"),
            ("EL", "GR", @"^\d{9}$", "EL123456789"),
            ("ES", "ES", @"^([A-Z]\d{7}[A-Z0-9]|\d{8}[A-Z])$", "ESX1234567X"),
            ("FI", "FI", @"^\d{8}$", "FI12345678"),
            ("FR", "FR", @"^[A-HJ-NP-Z0-9]{2}\d{9}$", "FR12345678901"),
            ("HR", "HR", @"^\d{11}$", "HR12345678901"),
            ("HU", "HU", @"^\d{8}$", "HU12345678"),
            ("IE", "IE", @"^(\d{7}[A-W][A-I]?|\d[A-Z+*]\d{5}[A-W])$", "IE1234567WA"),
            ("IT", "IT", @"^\d{11}$", "IT12345678901"),
            ("LT", "LT", @"^(\d{9}|\d{12})$", "LT123456789"),
            ("LU", "LU", @"^\d{8}$", "LU12345678"),
            ("LV", "LV", @"^\d{11}$", "LV12345678901"),
            ("MT", "MT", @"^\d{8}$", "MT12345678"),
            ("NL", "NL", @"^\d{9}B\d{2}$", "NL123456789B01"),
            ("PL", "PL", @"^\d{10}$", "PL1234567890"),
            ("PT", "PT", @"^\d{9}$", "PT123456789"),
            ("RO", "RO", @"^[1-9]\d{1,9}$", "RO1234567890"),
            ("SE", "SE", @"^\d{10}01$", "SE123456789001"),
            ("SI", "SI", @"^\d{8}$", "SI12345678"),
            ("SK", "SK", @"^\d{10}$", "SK1234567890"),
            ("GB", "GB", uk, "GB123456789"),
            ("XI", "GB", uk, "XI123456789"),
            ("CH", "CH", @"^E\d{9}(MWST|TVA|IVA)?$", "CHE123456789MWST"),
            ("NO", "NO", @"^\d{9}(MVA)?$", "NO123456789MVA"),
        };

        var formats = new Dictionary<string, VatNumberFormat>(StringComparer.OrdinalIgnoreCase);

        foreach (var (prefix, country, pattern, example) in entries)
            formats[prefix] = new VatNumberFormat(prefix, country, pattern, example);

        return formats;
    }
}
