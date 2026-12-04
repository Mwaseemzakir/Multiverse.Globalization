using System;
using System.Linq;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Countries;
using Multiverse.Globalization.Currencies;
using Multiverse.Globalization.EntityFrameworkCore;
using Multiverse.Globalization.Languages;
using Multiverse.Globalization.Tax;
using Xunit;

namespace Multiverse.Integrations.Tests;

public sealed class EntityFrameworkCoreTests : IDisposable
{
    public sealed class Customer
    {
        public int Id { get; set; }
        public Country Country { get; set; } = null!;
        public Currency Currency { get; set; } = null!;
        public Language? Language { get; set; }
        public Iban? Iban { get; set; }
        public VatNumber? Vat { get; set; }
    }

    private sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
    {
        public DbSet<Customer> Customers => Set<Customer>();

        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
            => builder.AddMultiverseConventions();
    }

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly DbContextOptions<ShopContext> _options;

    public EntityFrameworkCoreTests()
    {
        _connection.Open();
        _options = new DbContextOptionsBuilder<ShopContext>().UseSqlite(_connection).Options;

        using var context = new ShopContext(_options);
        context.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public void RoundTrips_AllTypes()
    {
        using (var context = new ShopContext(_options))
        {
            context.Customers.Add(new Customer
            {
                Country = Country.GetCountry("PK"),
                Currency = Currency.GetCurrency("PKR"),
                Language = Language.GetLanguage("ur"),
                Iban = Iban.Parse("PK36SCBL0000001123456702"),
                Vat = VatNumber.Parse("DE123456789"),
            });
            context.SaveChanges();
        }

        using (var context = new ShopContext(_options))
        {
            var customer = context.Customers.Single();

            Assert.Same(Country.GetCountry("PK"), customer.Country);
            Assert.Equal("PKR", customer.Currency.Code);
            Assert.Equal("ur", customer.Language!.Alpha2Code);
            Assert.Equal("PK36SCBL0000001123456702", customer.Iban!.Value);
            Assert.Equal("DE123456789", customer.Vat!.ToString());
        }
    }

    [Fact]
    public void StoresCompactCodes()
    {
        using (var context = new ShopContext(_options))
        {
            context.Customers.Add(new Customer { Country = Country.GetCountry("DE"), Currency = Currency.GetCurrency("EUR") });
            context.SaveChanges();
        }

        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Country || '|' || Currency FROM Customers";

        Assert.Equal("DE|EUR", command.ExecuteScalar());
    }

    [Fact]
    public void QueriesTranslateToCodeComparison()
    {
        using var context = new ShopContext(_options);
        var germany = Country.GetCountry("DE");

        var sql = context.Customers.Where(c => c.Country == germany).ToQueryString();

        Assert.Contains("'DE'", sql);
    }

    [Fact]
    public void Model_UsesCompactColumns()
    {
        using var context = new ShopContext(_options);
        var entity = context.Model.FindEntityType(typeof(Customer))!;

        Assert.Equal(2, entity.FindProperty(nameof(Customer.Country))!.GetMaxLength());
        Assert.Equal(3, entity.FindProperty(nameof(Customer.Currency))!.GetMaxLength());
        Assert.Equal(34, entity.FindProperty(nameof(Customer.Iban))!.GetMaxLength());
    }
}
