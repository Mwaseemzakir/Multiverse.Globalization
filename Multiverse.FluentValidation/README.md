# Multiverse.FluentValidation

[FluentValidation](https://docs.fluentvalidation.net/) rules backed by
[Multiverse](https://www.nuget.org/packages/Multiverse/) data.

```bash
dotnet add package Multiverse.FluentValidation
```

```csharp
using FluentValidation;
using Multiverse.Globalization.FluentValidation;

public sealed class AddressValidator : AbstractValidator<Address>
{
    public AddressValidator()
    {
        RuleFor(x => x.Country).NotEmpty().IsCountryCode();
        RuleFor(x => x.PostalCode).NotEmpty().IsPostalCodeFor(x => x.Country);
        RuleFor(x => x.Phone).IsPhoneNumberFor(x => x.Country);
        RuleFor(x => x.Currency).IsCurrencyCode();
        RuleFor(x => x.Iban).IsIbanFor(x => x.Country);
        RuleFor(x => x.VatNumber).IsVatNumberFor(x => x.Country);
    }
}
```

| Rule | Checks |
|---|---|
| `IsCountryCode()` | Current ISO 3166-1 alpha-2 code |
| `IsCurrencyCode()` | ISO 4217 code |
| `IsLanguageCode()` | ISO 639-1 or 639-2 code |
| `IsPostalCodeFor(x => x.Country)` | Postal code format of the selected country |
| `IsPhoneNumberFor(x => x.Country)` | Phone number plausible for the selected country |
| `IsIban()` / `IsIbanFor(...)` | IBAN length, structure, and checksum (and country) |
| `IsVatNumber()` / `IsVatNumberFor(...)` | VAT number format (EU, UK, CH, NO) |

Null and empty values pass every rule — chain `NotEmpty()` where a value is required. Each rule
has an error code (`"PostalCode"`, `"Iban"`, ...) for client-side mapping.
