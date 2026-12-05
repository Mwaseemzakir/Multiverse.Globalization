using System.Linq;
using FluentValidation;
using Multiverse.Globalization.FluentValidation;
using Xunit;

namespace Multiverse.Integrations.Tests;

public class FluentValidationTests
{
    public sealed class Address
    {
        public string Country { get; set; } = "";
        public string PostalCode { get; set; } = "";
        public string? Phone { get; set; }
        public string? Currency { get; set; }
        public string? Language { get; set; }
        public string? Iban { get; set; }
        public string? Vat { get; set; }
    }

    private sealed class AddressValidator : AbstractValidator<Address>
    {
        public AddressValidator()
        {
            RuleFor(x => x.Country).NotEmpty().IsCountryCode();
            RuleFor(x => x.PostalCode).NotEmpty().IsPostalCodeFor(x => x.Country);
            RuleFor(x => x.Phone!).IsPhoneNumberFor(x => x.Country);
            RuleFor(x => x.Currency!).IsCurrencyCode();
            RuleFor(x => x.Language!).IsLanguageCode();
            RuleFor(x => x.Iban!).IsIbanFor(x => x.Country);
            RuleFor(x => x.Vat!).IsVatNumberFor(x => x.Country);
        }
    }

    private static readonly AddressValidator Validator = new();

    [Fact]
    public void ValidAddress_Passes()
    {
        var result = Validator.Validate(new Address
        {
            Country = "PK",
            PostalCode = "44000",
            Phone = "0300 1234567",
            Currency = "PKR",
            Language = "ur",
            Iban = "PK36SCBL0000001123456702",
        });

        Assert.True(result.IsValid, string.Join("; ", result.Errors));
    }

    [Fact]
    public void PhoneRule_CountryWithoutNumberingPlan_StillRejectsMarkup()
    {
        var result = Validator.Validate(new Address { Country = "AQ", Phone = "<script>alert(1)</script>" });

        Assert.Contains(result.Errors, e => e.ErrorCode == "PhoneNumber");
    }

    [Fact]
    public void InvalidValues_ReportErrorCodes()
    {
        var result = Validator.Validate(new Address
        {
            Country = "DE",
            PostalCode = "1234",
            Phone = "12",
            Currency = "EURO",
            Language = "xx-invalid",
            Iban = "PK36SCBL0000001123456702",
            Vat = "DE12",
        });

        Assert.Equal(
            new[] { "CurrencyCode", "Iban", "LanguageCode", "PhoneNumber", "PostalCode", "VatNumber" },
            result.Errors.Select(e => e.ErrorCode).OrderBy(c => c, System.StringComparer.Ordinal));
    }

    [Fact]
    public void CountryCode_RejectsAlpha3AndUnknown()
    {
        Assert.Contains(Validator.Validate(new Address { Country = "PAK", PostalCode = "44000" }).Errors, e => e.ErrorCode == "CountryCode");
        Assert.Contains(Validator.Validate(new Address { Country = "ZZ", PostalCode = "44000" }).Errors, e => e.ErrorCode == "CountryCode");
    }

    [Fact]
    public void DependentRules_SkipWhileCountryIsUnknown()
    {
        var result = Validator.Validate(new Address { Country = "ZZ", PostalCode = "whatever" });

        Assert.Equal("CountryCode", Assert.Single(result.Errors).ErrorCode);
    }

    [Fact]
    public void NullOptionalValues_Pass()
    {
        Assert.True(Validator.Validate(new Address { Country = "US", PostalCode = "94043" }).IsValid);
    }

    [Fact]
    public void Message_UsesPropertyName()
    {
        var result = Validator.Validate(new Address { Country = "US", PostalCode = "ABC" });

        Assert.Equal("'Postal Code' is not a valid postal code for the selected country.", Assert.Single(result.Errors).ErrorMessage);
    }
}
