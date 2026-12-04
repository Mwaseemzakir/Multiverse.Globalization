namespace Multiverse.Globalization.Countries;

/// <summary>
/// Postal address form metadata for a country.
/// </summary>
public sealed partial class Country
{
    /// <summary>
    /// How this country's address form should look — required fields, the label for the state
    /// field ("State", "Province", "Prefecture"), the label for the postal code ("ZIP code",
    /// "Postcode", "PIN code") — and a <see cref="AddressForm.Validate"/> method for submitted
    /// addresses.
    /// </summary>
    public AddressForm AddressForm => field ??= AddressFormHelper.Create(this);
}
