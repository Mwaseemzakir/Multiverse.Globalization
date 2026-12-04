# Multiverse.EntityFrameworkCore

Store [Multiverse](https://www.nuget.org/packages/Multiverse/) types in Entity Framework Core as
compact ISO-code columns.

```bash
dotnet add package Multiverse.EntityFrameworkCore
```

```csharp
using Multiverse.Globalization.EntityFrameworkCore;

public sealed class Customer
{
    public int Id { get; set; }
    public Country Country { get; set; } = null!;   // stored as "PK"   — varchar(2)
    public Currency Currency { get; set; } = null!; // stored as "PKR"  — varchar(3)
    public Language? Language { get; set; }         // stored as "urd"  — varchar(3)
    public Iban? Iban { get; set; }                 // stored as "PK36SCBL0000001123456702"
}

public sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        => builder.AddMultiverseConventions();
}
```

Queries compare on the stored code, so `db.Customers.Where(c => c.Country == Country.GetCountry("PK"))`
translates to `WHERE Country = 'PK'`.

The converters (`CountryToAlpha2Converter`, `CurrencyToCodeConverter`, `LanguageToAlpha3Converter`,
`IbanToStringConverter`, `VatNumberToStringConverter`) are public if you prefer to configure
properties individually with `HasConversion<T>()`.
