---
_layout: landing
---

# Multiverse

Offline globalization data and behaviour for .NET: countries, currencies, languages, holidays,
time zones and more. It has no dependencies and supports .NET Framework 4.6.2 through .NET 9.

```bash
dotnet add package Multiverse
```

[Read the guide](../README.md) · [Browse the API](api/Multiverse.Globalization.yml) · [Try the playground](https://mwaseemzakir.github.io/Multiverse.Globalization/playground/) · [Release notes](../RELEASE_NOTES.md)

> [!TIP]
> **Try it without installing anything.** The [playground](https://mwaseemzakir.github.io/Multiverse.Globalization/playground/)
> runs the package in your browser with Blazor WebAssembly. Explore every country, validate IBANs and phone numbers,
> browse holiday calendars, or [write and run C#](https://mwaseemzakir.github.io/Multiverse.Globalization/playground/code) against it.

## One lookup, everything about a country

```csharp
using Multiverse.Globalization.Countries;

var pakistan = Country.GetCountry("PK");

Console.WriteLine($"{pakistan.Flag} {pakistan.Name}");      // 🇵🇰 Pakistan
Console.WriteLine(pakistan.Currency!.Name);                 // Pakistan Rupee
Console.WriteLine(pakistan.OfficialLanguages[0].Name);      // Urdu
Console.WriteLine(pakistan.CallingCode);                    // +92
```

## What's included

| Area | What you get |
|---|---|
| **Reference data** | ISO 3166 countries, ISO 4217 currencies, ISO 639 languages, ISO 3166-2 subdivisions, IANA time zones, locales, translations, emergency numbers, plug types |
| **Holidays** | Fixed and movable public holidays, including Easter, Eid and other Hijri holidays, Lunar New Year, Diwali, Vesak, and regional holidays for German states, Canadian provinces and US states |
| **Validation** | Postal codes, phone numbers, IBANs (mod-97) and VAT numbers, checked against the selected country |
| **Formatting** | Money, addresses and address forms per country |
| **Business days** | Weekend conventions, substitute days, and working-day arithmetic that skips national or regional holidays |

## Companion packages

| Package | Adds |
|---|---|
| [Multiverse.AspNetCore](../Multiverse.AspNetCore/README.md) | Validation attributes such as `[ValidCountry]` and `[ValidIban]`, plus one-line JSON setup |
| [Multiverse.FluentValidation](../Multiverse.FluentValidation/README.md) | Rules such as `.IsCountryCode()` and `.IsPostalCodeFor(x => x.Country)` |
| [Multiverse.EntityFrameworkCore](../Multiverse.EntityFrameworkCore/README.md) | Store `Country`, `Currency` and `Iban` as compact ISO-code columns |
