using System.Collections;
using System.Diagnostics;
using System.Text.Json;
using Multiverse.Globalization.Banking;
using Multiverse.Globalization.Serialization;
using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.UnitTests;

/// <summary>
/// Regression tests for hostile input and for callers trying to change the shared catalogs.
/// Each test names the attack it pins down.
/// </summary>
public class SecurityTests
{
    private const string Markup = "<img src=x onerror=alert(1)>";

    // ── Validation bypass ───────────────────────────────────────────

    [Theory]
    [InlineData("<svg onload=alert(1)>(312) 555-1234")]
    [InlineData("312-555-1234; DROP TABLE users")]
    [InlineData("call me: 312 555 1234")]
    [InlineData("+1 312 555 1234 +1")]
    [InlineData("312\n555\n1234")]
    public void PhoneNumber_WithTextAroundTheDigits_IsRejected(string input)
    {
        var us = Country.GetCountry("US");

        Assert.False(us.IsValidPhoneNumber(input));
    }

    [Theory]
    [InlineData("(312) 555-1234")]
    [InlineData("+1 312.555.1234")]
    [InlineData("312/555 1234")]
    [InlineData("  +13125551234  ")]
    public void PhoneNumber_WithOrdinarySeparators_IsAccepted(string input)
    {
        Assert.True(Country.GetCountry("US").IsValidPhoneNumber(input));
    }

    [Fact]
    public void PhoneNumber_IsWellFormed_ChecksShapeWithoutACountry()
    {
        Assert.True(PhoneNumber.IsWellFormed("+672 12 345"));
        Assert.False(PhoneNumber.IsWellFormed(Markup + "12345"));
        Assert.False(PhoneNumber.IsWellFormed("123"));
        Assert.False(PhoneNumber.IsWellFormed("+1234567890123456"));
        Assert.False(PhoneNumber.IsWellFormed("12345" + new string(' ', 100) + "67890")); // over the input length cap
    }

    [Theory]
    [InlineData("US", "١٢٣٤٥")] // Arabic-Indic digits
    [InlineData("US", "１２３４５")] // full-width digits
    [InlineData("DE", "१०११५")] // Devanagari digits
    public void PostalCode_WithNonAsciiDigits_IsRejected(string country, string postalCode)
    {
        Assert.False(Country.GetCountry(country).Locale!.IsValidPostalCode(postalCode));
    }

    [Fact]
    public void PostalCode_LongerThanAnyRealCode_IsRejected()
    {
        Assert.False(Country.GetCountry("US").Locale!.IsValidPostalCode(new string('1', 10_000)));
    }

    [Theory]
    [InlineData("CHE123456789MWſT")] // long s folds to 'S' when upper-cased
    [InlineData("DE１２３４５６７８９")]
    public void VatNumber_WithNonAsciiLookalikes_IsRejected(string input)
    {
        Assert.False(VatNumber.IsValid(input));
    }

    [Fact]
    public void Currency_NumericCodeZero_DoesNotParseToTheNoneSentinel()
    {
        Assert.False(Currency.TryParse("0", out _));
        Assert.False(Currency.TryParse("000", out _));
    }

    // ── Injection ───────────────────────────────────────────────────

    [Fact]
    public void FormatAddress_PlaceholderInAValue_IsNotExpanded()
    {
        var address = Country.GetCountry("US").Locale!.FormatAddress(
            street: "{country}", city: "{postalCode}", state: "TX", postalCode: "73301", country: "USA");

        Assert.Equal("{country}\n{postalCode}, TX 73301\nUSA", address);
    }

    [Fact]
    public void FormatAddress_LineBreakInAValue_CannotAddALine()
    {
        var address = Country.GetCountry("US").Locale!.FormatAddress(
            street: "1 Main St", city: "Austin", state: "TX", postalCode: "73301\nFORGED LINE\r\nANOTHER\u2028", country: null);

        Assert.Equal(2, address.Split('\n').Length);
    }

    [Fact]
    public void ExceptionMessages_DoNotCarryRawInput()
    {
        var hostile = "XX\r\nINFO forged log entry " + new string('A', 100_000);

        var ex = Assert.Throws<CountryNotFoundException>(() => Country.GetCountry(hostile));

        Assert.DoesNotContain('\n', ex.Message);
        Assert.DoesNotContain('\r', ex.Message);
        Assert.True(ex.Message.Length < 200);
    }

    [Fact]
    public void IbanAndVat_ParseErrors_DoNotRepeatTheAccountNumber()
    {
        const string iban = "DE89370400440532013001"; // bad checksum

        var ibanError = Assert.Throws<FormatException>(() => Iban.Parse(iban));
        var vatError = Assert.Throws<FormatException>(() => VatNumber.Parse("DE12345"));

        Assert.DoesNotContain(iban, ibanError.Message);
        Assert.DoesNotContain("12345", vatError.Message);
    }

    [Fact]
    public void JsonConverter_IbanError_DoesNotRepeatTheAccountNumber()
    {
        var options = new JsonSerializerOptions().AddMultiverseConverters();
        const string iban = "DE89370400440532013001";

        var ex = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Iban>($"\"{iban}\"", options));

        Assert.DoesNotContain(iban, ex.Message);
    }

    // ── Denial of service ───────────────────────────────────────────

    [Fact]
    public void Search_WithAHugeTerm_ReturnsQuickly()
    {
        var watch = Stopwatch.StartNew();

        var results = Country.Search(new string('x', 1_000_000));

        Assert.Empty(results);
        Assert.True(watch.ElapsedMilliseconds < 500, $"Search took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Iban_WithAHugeInput_IsRejectedOnLength()
    {
        Assert.Equal(IbanError.InvalidLength, Iban.Validate("DE" + new string('0', 1_000_000)));
    }

    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void AddBusinessDays_BeyondTheCalendar_FailsFast(int businessDays)
    {
        var watch = Stopwatch.StartNew();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Country.GetCountry("DE").AddBusinessDays(new DateTime(2025, 1, 1), businessDays));

        Assert.True(watch.ElapsedMilliseconds < 500, $"AddBusinessDays took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void CountBusinessDays_UpToDateTimeMaxValue_DoesNotThrow()
    {
        var count = Country.GetCountry("DE").CountBusinessDays(new DateTime(9999, 12, 1), DateTime.MaxValue);

        Assert.InRange(count, 15, 23);
    }

    [Fact]
    public void HolidayCalendar_WalkingEveryYear_StillAnswersCorrectly()
    {
        var calendar = Country.GetCountry("US").HolidayCalendar;

        for (var year = 1583; year <= 9999; year += 97)
            calendar.GetHolidays(year);

        Assert.True(calendar.IsHoliday(new DateTime(2025, 7, 4)));
        Assert.False(calendar.IsHoliday(new DateTime(2025, 7, 8)));
    }

    // ── Shared catalogs cannot be changed by a caller ───────────────

    public static IEnumerable<object[]> SharedCollections()
    {
        var us = Country.GetCountry("US");

        yield return ["Country.GetAll", Country.GetAll()];
        yield return ["Country.GetCurrent", Country.GetCurrent()];
        yield return ["Currency.GetAll", Currency.GetAll()];
        yield return ["Language.GetAll", Language.GetAll()];
        yield return ["Country.OfficialLanguages", us.OfficialLanguages];
        yield return ["Country.BorderingCountries", us.BorderingCountries];
        yield return ["Country.AlternativeTlds", Country.GetCountry("GB").AlternativeTlds];
        yield return ["Country.WeekendDays", us.WeekendDays];
        yield return ["WeekendHelper.Default", WeekendHelper.Default];
        yield return ["ElectricalSystem.PlugTypes", us.ElectricalSystem!.PlugTypes];
        yield return ["AddressForm.StateOptions", us.AddressForm.StateOptions];
        yield return ["HolidayHelper.All[US]", HolidayHelper.All["US"]];
        yield return ["MovableHolidayHelper.All[US]", MovableHolidayHelper.All["US"]];
        yield return ["EmergencyNumberHelper.All[US]", EmergencyNumberHelper.All["US"]];
        yield return ["SubdivisionHelper.All[US]", SubdivisionHelper.All["US"]];
        yield return ["TimeZoneHelper.All[US]", TimeZoneHelper.All["US"]];
        yield return ["RegionalHolidayHelper.Exclusions[CH-VS]", RegionalHolidayHelper.Exclusions["CH-VS"]];
        yield return ["HolidayCalendar.ExcludedNationalHolidays", Country.GetCountry("CH").GetHolidayCalendar("VS").ExcludedNationalHolidays];
    }

    [Theory]
    [MemberData(nameof(SharedCollections))]
    public void SharedList_CannotBeCastBackAndModified(string name, IEnumerable collection)
    {
        Assert.False(collection is Array, $"{name} is a writable array");

        if (collection is IList list)
            Assert.True(list.IsReadOnly, $"{name} is a writable list");
        else
            Assert.Fail($"{name} should be a read-only list wrapper");
    }

    public static IEnumerable<object[]> SharedDictionaries()
    {
        yield return ["CountryHelper.Alpha2CodeMap", CountryHelper.Alpha2CodeMap];
        yield return ["CountryHelper.NameAliases", CountryHelper.NameAliases];
        yield return ["CurrencyHelper.CodeMap", CurrencyHelper.CodeMap];
        yield return ["LanguageHelper.Alpha2CodeMap", LanguageHelper.Alpha2CodeMap];
        yield return ["Country.Translations", Country.GetCountry("DE").Translations];
        yield return ["CountryTranslationHelper.All", CountryTranslationHelper.All];
        yield return ["IbanHelper.All", IbanHelper.All];
        yield return ["VatNumberHelper.All", VatNumberHelper.All];
        yield return ["PhoneFormatHelper.All", PhoneFormatHelper.All];
        yield return ["CountryLocaleHelper.All", CountryLocaleHelper.All];
        yield return ["WeekendHelper.Exceptions", WeekendHelper.Exceptions];
        yield return ["HolidayHelper.All", HolidayHelper.All];
        yield return ["HolidayObservanceHelper.Rules", HolidayObservanceHelper.Rules];
    }

    [Theory]
    [MemberData(nameof(SharedDictionaries))]
    public void SharedDictionary_CannotBeCastBackAndModified(string name, object dictionary)
    {
        // FrozenDictionary (.NET 8+) and ReadOnlyDictionary both report read-only through IDictionary.
        var writable = Assert.IsAssignableFrom<IDictionary>(dictionary);

        Assert.True(writable.IsReadOnly, $"{name} is a writable dictionary");
    }

    [Fact]
    public void CatalogContents_AreIntactAfterAttemptedTampering()
    {
        var before = Country.GetAll().Count;

        Assert.ThrowsAny<NotSupportedException>(() => ((IList<Country>)Country.GetAll()).Clear());
        Assert.ThrowsAny<NotSupportedException>(() => ((IList<Holiday>)HolidayHelper.All["US"]).Clear());

        Assert.Equal(before, Country.GetAll().Count);
        Assert.NotEmpty(Country.GetCountry("US").Holidays);
    }
}
