namespace Multiverse.Globalization.Countries;

/// <summary>A field of a postal address form.</summary>
public enum AddressField
{
    /// <summary>Street address line.</summary>
    Street,

    /// <summary>City, town, or locality.</summary>
    City,

    /// <summary>State, province, prefecture, emirate, or county.</summary>
    State,

    /// <summary>Postal or ZIP code.</summary>
    PostalCode
}

/// <summary>One problem found by <see cref="AddressForm.Validate"/>.</summary>
public sealed class AddressValidationError
{
    internal AddressValidationError(AddressField field, string message)
    {
        Field = field;
        Message = message;
    }

    /// <summary>The field the problem belongs to.</summary>
    public AddressField Field { get; }

    /// <summary>A message suitable for showing next to the field, e.g. "ZIP code is required."</summary>
    public string Message { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{Field}: {Message}";
}

/// <summary>
/// How a country's postal address form should look: which fields are required and what they
/// are called. Drives checkout and sign-up forms that adapt to the selected country — "ZIP
/// code" and a required state for the US, "Postcode" and an optional county for the UK, no
/// postal code at all for the UAE.
/// </summary>
public sealed class AddressForm
{
    // Territories and military "states" that appear in US addresses but are not among the
    // 50 states and DC of the country's subdivision list.
    private static readonly Subdivisions.Subdivision[] UsExtraStates =
    [
        new("US-AS", "American Samoa", "Territory"),
        new("US-GU", "Guam", "Territory"),
        new("US-MP", "Northern Mariana Islands", "Territory"),
        new("US-PR", "Puerto Rico", "Territory"),
        new("US-UM", "United States Minor Outlying Islands", "Territory"),
        new("US-VI", "U.S. Virgin Islands", "Territory"),
        new("US-AA", "Armed Forces Americas", "Military"),
        new("US-AE", "Armed Forces Europe", "Military"),
        new("US-AP", "Armed Forces Pacific", "Military"),
    ];

    private readonly Country _country;
    private readonly bool _validatesStateAgainstSubdivisions;
    private IReadOnlyList<Subdivisions.Subdivision>? _stateOptions;

    internal AddressForm(
        Country country,
        bool requiresCity,
        bool requiresState,
        bool requiresPostalCode,
        string stateLabel,
        string postalCodeLabel,
        bool validatesStateAgainstSubdivisions)
    {
        _country = country;
        RequiresCity = requiresCity;
        RequiresState = requiresState;
        RequiresPostalCode = requiresPostalCode;
        StateLabel = stateLabel;
        PostalCodeLabel = postalCodeLabel;
        _validatesStateAgainstSubdivisions = validatesStateAgainstSubdivisions;
    }

    /// <summary>Whether the city field is required. False for Japan, where the locality is part of the street lines.</summary>
    public bool RequiresCity { get; }

    /// <summary>Whether the state/province field is required, e.g. true for the US, Canada, and India.</summary>
    public bool RequiresState { get; }

    /// <summary>Whether a postal code is required. False where the country has none, and for Ireland's optional Eircode.</summary>
    public bool RequiresPostalCode { get; }

    /// <summary>Whether the country uses postal codes at all — hide the field when false.</summary>
    public bool HasPostalCodes => _country.Locale?.HasPostalCodes ?? false;

    /// <summary>Label for the state field: "State", "Province", "Prefecture", "County", "Emirate", "Canton", ...</summary>
    public string StateLabel { get; }

    /// <summary>Label for the postal-code field: "ZIP code", "Postcode", "PIN code", "CEP", "Eircode", "Postal code".</summary>
    public string PostalCodeLabel { get; }

    /// <summary>
    /// The values offered for the state field, where they are the complete list of what an
    /// address may contain (the US, Canada, and Australia). Empty elsewhere — show a free-text
    /// field instead. For the US this includes the territories and the military address states
    /// (AA, AE, AP) that <see cref="Validate"/> accepts, so a dropdown built from it can submit
    /// every valid address.
    /// </summary>
    public IReadOnlyList<Subdivisions.Subdivision> StateOptions
        => _stateOptions ??= !_validatesStateAgainstSubdivisions
            ? []
            : _country.Alpha2Code == "US"
                ? _country.Subdivisions.Concat(UsExtraStates).ToList().AsReadOnly()
                : _country.Subdivisions;

    /// <summary>
    /// Checks an address against this form: required fields present, postal code in the
    /// country's format, and — where <see cref="StateOptions"/> is populated — a state that
    /// matches one of them by code ("CA", "US-CA") or name ("California").
    /// </summary>
    /// <returns>The problems found, empty when the address is acceptable.</returns>
    public IReadOnlyList<AddressValidationError> Validate(
        string? street, string? city = null, string? state = null, string? postalCode = null)
    {
        var errors = new List<AddressValidationError>();

        if (IsBlank(street))
            errors.Add(new AddressValidationError(AddressField.Street, "Street address is required."));

        if (RequiresCity && IsBlank(city))
            errors.Add(new AddressValidationError(AddressField.City, "City is required."));

        if (IsBlank(state))
        {
            if (RequiresState)
                errors.Add(new AddressValidationError(AddressField.State, $"{StateLabel} is required."));
        }
        else if (_validatesStateAgainstSubdivisions && !IsKnownState(state!))
        {
            // Messages never repeat what was entered: they are made to be shown next to the field,
            // and echoing the input would carry any markup in it straight into the page.
            errors.Add(new AddressValidationError(AddressField.State, $"This is not a recognised {StateLabel.ToLowerInvariant()}."));
        }

        if (IsBlank(postalCode))
        {
            if (RequiresPostalCode)
                errors.Add(new AddressValidationError(AddressField.PostalCode, $"{PostalCodeLabel} is required."));
        }
        else if (_country.Locale is { } locale && !locale.IsValidPostalCode(postalCode))
        {
            errors.Add(new AddressValidationError(AddressField.PostalCode, HasPostalCodes
                ? $"This is not a valid {PostalCodeLabel}."
                : $"{_country.Name} does not use postal codes."));
        }

        return errors.AsReadOnly();
    }

    /// <summary>Whether <see cref="Validate"/> finds no problems.</summary>
    public bool IsValid(string? street, string? city = null, string? state = null, string? postalCode = null)
        => Validate(street, city, state, postalCode).Count == 0;

    /// <inheritdoc/>
    public override string ToString()
        => $"{_country.Alpha2Code}: {StateLabel}{(RequiresState ? " (required)" : "")}, {PostalCodeLabel}{(RequiresPostalCode ? " (required)" : "")}";

    private bool IsKnownState(string state)
    {
        var value = state.Trim();
        var prefix = _country.Alpha2Code + "-";

        foreach (var subdivision in StateOptions)
        {
            var shortCode = subdivision.Code.StartsWith(prefix, StringComparison.Ordinal)
                ? subdivision.Code.Substring(prefix.Length)
                : subdivision.Code;

            if (string.Equals(value, subdivision.Code, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, shortCode, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, subdivision.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);
}

/// <summary>
/// Builds each country's <see cref="AddressForm"/> from explicit overrides and sensible
/// defaults: city required, state optional, postal code required when the country uses them.
/// </summary>
internal static class AddressFormHelper
{
    private sealed class Rule(
        bool? RequiresState = null,
        string? StateLabel = null,
        string? PostalCodeLabel = null,
        bool? RequiresPostalCode = null,
        bool RequiresCity = true,
        bool ValidateState = false)
    {
        public bool? RequiresState { get; } = RequiresState;
        public string? StateLabel { get; } = StateLabel;
        public string? PostalCodeLabel { get; } = PostalCodeLabel;
        public bool? RequiresPostalCode { get; } = RequiresPostalCode;
        public bool RequiresCity { get; } = RequiresCity;
        public bool ValidateState { get; } = ValidateState;
    }

    private static readonly Dictionary<string, Rule> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["US"] = new(RequiresState: true, StateLabel: "State", PostalCodeLabel: "ZIP code", ValidateState: true),
        ["CA"] = new(RequiresState: true, StateLabel: "Province", ValidateState: true),
        ["AU"] = new(RequiresState: true, StateLabel: "State", PostalCodeLabel: "Postcode", ValidateState: true),
        ["BR"] = new(RequiresState: true, StateLabel: "State", PostalCodeLabel: "CEP"),
        ["MX"] = new(RequiresState: true, StateLabel: "State"),
        ["IN"] = new(RequiresState: true, StateLabel: "State", PostalCodeLabel: "PIN code"),
        ["CN"] = new(RequiresState: true, StateLabel: "Province"),
        ["JP"] = new(RequiresState: true, StateLabel: "Prefecture", RequiresCity: false),
        ["IT"] = new(RequiresState: true, StateLabel: "Province", PostalCodeLabel: "CAP"),
        ["ES"] = new(RequiresState: true, StateLabel: "Province"),
        ["AE"] = new(RequiresState: true, StateLabel: "Emirate"),
        ["GB"] = new(StateLabel: "County", PostalCodeLabel: "Postcode"),
        ["IE"] = new(StateLabel: "County", PostalCodeLabel: "Eircode", RequiresPostalCode: false),
        ["NZ"] = new(PostalCodeLabel: "Postcode"),
        ["DE"] = new(PostalCodeLabel: "PLZ"),
        ["AT"] = new(PostalCodeLabel: "PLZ"),
        ["CH"] = new(StateLabel: "Canton", PostalCodeLabel: "PLZ"),
    };

    internal static AddressForm Create(Country country)
    {
        Rules.TryGetValue(country.Alpha2Code, out var rule);
        rule ??= new Rule();

        var hasPostalCodes = country.Locale?.HasPostalCodes ?? false;

        // Without an explicit label, name the field after the country's subdivisions
        // ("Canton", "Prefecture", "Region") so the form reads naturally.
        var subdivisionType = country.Subdivisions.FirstOrDefault()?.Type;
        var stateLabel = rule.StateLabel
            ?? (string.IsNullOrEmpty(subdivisionType) ? "Region" : subdivisionType!);

        return new AddressForm(
            country,
            requiresCity: rule.RequiresCity,
            requiresState: rule.RequiresState ?? false,
            requiresPostalCode: hasPostalCodes && (rule.RequiresPostalCode ?? true),
            stateLabel: stateLabel,
            postalCodeLabel: rule.PostalCodeLabel ?? "Postal code",
            validatesStateAgainstSubdivisions: rule.ValidateState && country.Subdivisions.Count > 0);
    }
}
