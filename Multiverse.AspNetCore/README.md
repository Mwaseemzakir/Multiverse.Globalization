# Multiverse.AspNetCore

ASP.NET Core integration for [Multiverse](https://www.nuget.org/packages/Multiverse/): validation
attributes for international data, and one-line JSON setup.

```bash
dotnet add package Multiverse.AspNetCore
```

## Validation attributes

```csharp
using Multiverse.Globalization.AspNetCore;

public sealed class CheckoutRequest
{
    [Required, ValidCountry]                        // "PK", "DE", "US" — current ISO 3166-1 alpha-2
    public string Country { get; set; } = "";

    [Required, ValidPostalCode(nameof(Country))]    // checked against the selected country's format
    public string PostalCode { get; set; } = "";

    [ValidPhoneNumber(nameof(Country))]             // "+92 300 1234567", "0300 1234567", ...
    public string? Phone { get; set; }

    [ValidCurrency]                                 // ISO 4217
    public string Currency { get; set; } = "USD";

    [ValidIban]                                     // country, length, BBAN layout, mod-97 checksum
    public string? Iban { get; set; }

    [ValidVatNumber(nameof(Country))]               // EU, UK, CH, NO formats
    public string? VatNumber { get; set; }
}
```

Null and empty values pass — combine with `[Required]`. Rules that depend on another property
skip the check while that country is empty or unrecognised, so the user sees one error, not two.

## JSON and binding

```csharp
builder.Services.AddMultiverse();   // Country, Currency, Language, Iban, VatNumber ⇄ ISO codes

app.MapGet("/holidays/{country}/{year:int}", (Country country, int year) => country.GetHolidays(year));
```

`Country`, `Currency`, and `Language` implement `IParsable<T>`, so route and query binding works
without any registration; `AddMultiverse()` makes request and response bodies use
`{"country":"PK"}` rather than the full object.
