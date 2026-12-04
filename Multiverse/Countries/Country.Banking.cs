using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.Countries;

/// <summary>
/// IBAN and VAT-number validation scoped to a country.
/// </summary>
public sealed partial class Country
{
    // ── IBAN ────────────────────────────────────────────────────────

    /// <summary>
    /// This country's registered IBAN format, or null if it does not issue IBANs
    /// (the United States, Canada, Australia, and most of Asia, for example).
    /// </summary>
    public IbanFormat? IbanFormat => IbanHelper.GetFormat(Alpha2Code);

    /// <summary>Whether bank accounts in this country are identified by IBAN.</summary>
    public bool UsesIban => IbanFormat is not null;

    /// <summary>
    /// Checks whether the input is a valid IBAN issued in this country — correct prefix, length,
    /// BBAN layout, and mod-97 check digits. A valid German IBAN is rejected for France.
    /// </summary>
    public bool IsValidIban(string? input)
        => Iban.TryParse(input, out var iban) && iban!.CountryCode == Alpha2Code;

    // ── VAT ─────────────────────────────────────────────────────────

    /// <summary>
    /// The VAT-number format for this country, or null where none is modelled. Covers the 27 EU
    /// member states plus the United Kingdom, Switzerland, and Norway.
    /// </summary>
    public VatNumberFormat? VatNumberFormat => VatNumberHelper.GetFormatForCountry(Alpha2Code);

    /// <summary>
    /// Checks whether the input is a well-formed VAT number for this country, with or without its
    /// prefix ("DE123456789" or "123456789"). Greece is matched on its "EL" prefix and the UK
    /// accepts both "GB" and Northern Ireland's "XI".
    /// <para>
    /// This is a format check. It does not confirm the number is registered; use the EU VIES
    /// service or HMRC for that.
    /// </para>
    /// </summary>
    public bool IsValidVatNumber(string? input)
        => VatNumber.TryParse(input, Alpha2Code, out _);
}
