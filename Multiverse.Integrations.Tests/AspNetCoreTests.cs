using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Multiverse.Globalization.AspNetCore;
using Multiverse.Globalization.Countries;
using Xunit;

namespace Multiverse.Integrations.Tests;

public class AspNetCoreTests
{
    private sealed class Checkout
    {
        [Required, ValidCountry] public string Country { get; set; } = "";
        [ValidPostalCode(nameof(Country))] public string? PostalCode { get; set; }
        [ValidPhoneNumber(nameof(Country))] public string? Phone { get; set; }
        [ValidCurrency] public string? Currency { get; set; }
        [ValidLanguage] public string? Language { get; set; }
        [ValidIban] public string? Iban { get; set; }
        [ValidIban(nameof(Country))] public string? LocalIban { get; set; }
        [ValidVatNumber(nameof(Country))] public string? Vat { get; set; }
    }

    private sealed class TypedCheckout
    {
        [ValidCountry] public Country? Country { get; set; }
        [ValidPostalCode(nameof(Country))] public string? PostalCode { get; set; }
    }

    private sealed class Broken
    {
        [ValidPostalCode("Missing")] public string? PostalCode { get; set; }
    }

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void ValidModel_HasNoErrors()
    {
        var model = new Checkout
        {
            Country = "DE",
            PostalCode = "10115",
            Phone = "+49 30 123456",
            Currency = "EUR",
            Language = "de",
            Iban = "GB29NWBK60161331926819",
            LocalIban = "DE89 3704 0044 0532 0130 00",
            Vat = "DE123456789",
        };

        Assert.Empty(Validate(model));
    }

    [Fact]
    public void InvalidValues_AreReportedPerMember()
    {
        var model = new Checkout
        {
            Country = "DE",
            PostalCode = "ABCDE",
            Currency = "EURO",
            Language = "Klingon",
            Iban = "GB29NWBK60161331926818",
            LocalIban = "GB29NWBK60161331926819",
            Vat = "FR12345678901",
        };

        var members = Validate(model).SelectMany(r => r.MemberNames).ToHashSet();

        Assert.Equal(
            new HashSet<string> { "PostalCode", "Currency", "Language", "Iban", "LocalIban", "Vat" },
            members);
    }

    [Theory]
    [InlineData("PK", true)]
    [InlineData("pk", true)]
    [InlineData("PAK", false)]       // alpha-2 only by default
    [InlineData("Pakistan", false)]
    [InlineData("AN", false)]        // formerly assigned
    [InlineData("XX", false)]
    public void ValidCountry_DefaultsToCurrentAlpha2(string value, bool valid)
    {
        Assert.Equal(valid, new ValidCountryAttribute().IsValid(value));
    }

    [Theory]
    [InlineData("de", true)]
    [InlineData("ger", true)]
    [InlineData("deu", true)]
    [InlineData("German", false)]
    public void ValidLanguage_AcceptsEveryIsoCodeForm(string value, bool valid)
    {
        Assert.Equal(valid, new ValidLanguageAttribute().IsValid(value));
    }

    [Fact]
    public void ValidCountry_FormatAnyAndAllowLegacy()
    {
        Assert.True(new ValidCountryAttribute { Format = CountryCodeFormat.Any }.IsValid("Pakistan"));
        Assert.True(new ValidCountryAttribute { Format = CountryCodeFormat.Alpha3 }.IsValid("PAK"));
        Assert.True(new ValidCountryAttribute { AllowLegacy = true }.IsValid("AN"));
    }

    [Fact]
    public void DependentRules_SkipWhileCountryIsUnknown()
    {
        var model = new Checkout { Country = "XX", PostalCode = "anything" };

        var errors = Validate(model);

        Assert.Single(errors);
        Assert.Contains("Country", errors[0].MemberNames);
    }

    [Fact]
    public void DependentRules_ReadTypedCountryProperty()
    {
        var model = new TypedCheckout { Country = Country.GetCountry("US"), PostalCode = "ABC" };

        Assert.Contains(Validate(model), r => r.MemberNames.Contains("PostalCode"));
    }

    [Fact]
    public void UnknownCountryProperty_ThrowsHelpfulError()
    {
        var ex = Assert.Throws<System.InvalidOperationException>(() => Validate(new Broken { PostalCode = "123" }));

        Assert.Contains("Missing", ex.Message);
    }

    [Fact]
    public void ErrorMessage_UsesDisplayName()
    {
        var errors = Validate(new Checkout { Country = "US", PostalCode = "ABC" });

        Assert.Equal("The PostalCode field is not a valid postal code for the selected country.", errors.Single().ErrorMessage);
    }

    [Fact]
    public void AddMultiverse_ConfiguresMinimalApiAndMvcJson()
    {
        var provider = new ServiceCollection().AddMultiverse().BuildServiceProvider();

        var minimal = provider.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        var mvc = provider.GetRequiredService<IOptions<Microsoft.AspNetCore.Mvc.JsonOptions>>().Value.JsonSerializerOptions;

        Assert.Equal("\"PK\"", JsonSerializer.Serialize(Country.GetCountry("PK"), minimal));
        Assert.Equal("\"PK\"", JsonSerializer.Serialize(Country.GetCountry("PK"), mvc));
    }

    [Fact]
    public void ValidPhoneNumber_CountryWithoutNumberingPlan_StillRejectsMarkup()
    {
        // Antarctica is a current ISO country with no phone format on record; it used to switch
        // phone validation off entirely.
        var errors = Validate(new Checkout { Country = "AQ", Phone = "<script>alert(1)</script>" });

        Assert.Contains(errors, r => r.MemberNames.Contains("Phone"));
        Assert.Empty(Validate(new Checkout { Country = "AQ", Phone = "+672 12 345" }));
    }

    [Fact]
    public void ValidCurrencyAndLanguage_RejectTheNoneSentinels()
    {
        Assert.False(new ValidCurrencyAttribute().IsValid(Multiverse.Globalization.Currencies.CurrencyHelper.None));
        Assert.True(new ValidCurrencyAttribute().IsValid(Multiverse.Globalization.Currencies.Currency.GetCurrency("EUR")));
        Assert.False(new ValidLanguageAttribute().IsValid(Multiverse.Globalization.Languages.LanguageHelper.None));
        Assert.True(new ValidLanguageAttribute().IsValid(Multiverse.Globalization.Languages.Language.GetLanguage("de")));
    }

    [Fact]
    public void StandaloneValidation_WithoutAContext_ReturnsFalseInsteadOfThrowing()
    {
        Assert.False(new ValidIbanAttribute().IsValid(42));
        Assert.False(new ValidIbanAttribute().IsValid("not an iban"));
        Assert.False(new ValidVatNumberAttribute().IsValid("DE1"));
        Assert.True(new ValidVatNumberAttribute().IsValid("DE123456789"));
    }
}
