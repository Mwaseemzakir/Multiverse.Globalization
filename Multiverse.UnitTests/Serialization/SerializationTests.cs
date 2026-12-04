using System.ComponentModel;
using System.Text.Json;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Serialization;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.UnitTests.Serialization;

public class SerializationTests
{
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions().AddMultiverseConverters();

    private sealed class Order
    {
        public Country? ShipTo { get; set; }
        public Currency? Currency { get; set; }
        public Language? Language { get; set; }
        public Iban? Iban { get; set; }
        public VatNumber? Vat { get; set; }
    }

    // ── TryParse / IParsable ────────────────────────────────────────

    [Theory]
    [InlineData("PK")]
    [InlineData("pak")]
    [InlineData("586")]
    [InlineData("Pakistan")]
    public void Country_TryParse_AcceptsAnyIdentifier(string input)
    {
        Assert.True(Country.TryParse(input, out var country));
        Assert.Equal("PK", country!.Alpha2Code);
    }

    [Fact]
    public void TryParse_Unknown_ReturnsFalse()
    {
        Assert.False(Country.TryParse("Atlantis", out _));
        Assert.False(Currency.TryParse(null, out _));
        Assert.False(Language.TryParse("zz-unknown", out _));
    }

    [Fact]
    public void Parse_ViaIParsable_Works()
    {
        Assert.Equal("EUR", ParseVia<Currency>("eur").Code);
        Assert.Equal("fr", ParseVia<Language>("French").Alpha2Code);
        Assert.Throws<FormatException>(() => ParseVia<Country>("Atlantis"));
    }

    private static T ParseVia<T>(string s) where T : IParsable<T> => T.Parse(s, null);

    // ── TypeConverter ───────────────────────────────────────────────

    [Fact]
    public void TypeConverter_RoundTripsCountry()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Country));

        Assert.Same(Country.GetCountry("DE"), converter.ConvertFromInvariantString("Germany"));
        Assert.Equal("DE", converter.ConvertToInvariantString(Country.GetCountry("DE")));
    }

    [Fact]
    public void TypeConverter_UnknownValue_Throws()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Currency));

        Assert.Throws<FormatException>(() => converter.ConvertFromInvariantString("XYZ123"));
    }

    // ── JSON ────────────────────────────────────────────────────────

    [Fact]
    public void Json_WritesCompactCodes()
    {
        var order = new Order
        {
            ShipTo = Country.GetCountry("PK"),
            Currency = Currency.GetCurrency("PKR"),
            Language = Language.GetLanguage("ur"),
            Iban = Iban.Parse("PK36SCBL0000001123456702"),
            Vat = VatNumber.Parse("DE123456789"),
        };

        var json = JsonSerializer.Serialize(order, Options);

        Assert.Equal(
            """{"ShipTo":"PK","Currency":"PKR","Language":"ur","Iban":"PK36SCBL0000001123456702","Vat":"DE123456789"}""",
            json);
    }

    [Fact]
    public void Json_ReadsAnyIdentifier()
    {
        var order = JsonSerializer.Deserialize<Order>(
            """{"ShipTo":"Germany","Currency":"eur","Language":"ger","Iban":"DE89 3704 0044 0532 0130 00","Vat":null}""",
            Options)!;

        Assert.Equal("DE", order.ShipTo!.Alpha2Code);
        Assert.Equal("EUR", order.Currency!.Code);
        Assert.Equal("de", order.Language!.Alpha2Code);
        Assert.Equal("DE89370400440532013000", order.Iban!.Value);
        Assert.Null(order.Vat);
    }

    [Fact]
    public void Json_InvalidValue_ThrowsJsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Order>("""{"ShipTo":"Atlantis"}""", Options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Order>("""{"Iban":"DE00"}""", Options));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Order>("""{"ShipTo":42}""", Options));
    }

    [Fact]
    public void Json_CountryAsDictionaryKey()
    {
        var totals = new Dictionary<Country, decimal> { [Country.GetCountry("US")] = 10m };

        var json = JsonSerializer.Serialize(totals, Options);
        var back = JsonSerializer.Deserialize<Dictionary<Country, decimal>>(json, Options)!;

        Assert.Equal("""{"US":10}""", json);
        Assert.Equal(10m, back[Country.GetCountry("US")]);
    }

    [Fact]
    public void AddMultiverseConverters_IsIdempotent()
    {
        var options = new JsonSerializerOptions().AddMultiverseConverters().AddMultiverseConverters();

        Assert.Equal(5, options.Converters.Count);
    }

    [Theory]
    [InlineData("840", "USD")]
    [InlineData("008", "ALL")]
    [InlineData(" 978 ", "EUR")]
    [InlineData("eur", "EUR")]
    public void Currency_TryParse_ResolvesNumericCodes(string input, string code)
    {
        Assert.True(Currency.TryParse(input, out var currency));
        Assert.Equal(code, currency!.Code);
    }

    [Fact]
    public void Currency_TryParse_RejectsUnknownNumericCode()
    {
        Assert.False(Currency.TryParse("999999", out _));
    }
}
