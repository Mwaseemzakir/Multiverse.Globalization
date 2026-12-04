using Multiverse.Globalization.Tax;

namespace Multiverse.Globalization.UnitTests.Tax;

public class VatNumberTests
{
    public static IEnumerable<object[]> Examples
        => VatNumberHelper.All.Values.Select(f => new object[] { f.Example });

    [Theory]
    [MemberData(nameof(Examples))]
    public void EveryFormatExample_Parses(string example)
    {
        Assert.True(VatNumber.IsValid(example), example);
    }

    [Fact]
    public void Covers27EuMemberStatesPlusUkChNo()
    {
        Assert.Equal(28, VatNumberHelper.All.Keys.Count(VatNumberHelper.IsEuPrefix));
        Assert.NotNull(VatNumberHelper.GetFormatForPrefix("GB"));
        Assert.NotNull(VatNumberHelper.GetFormatForPrefix("CH"));
        Assert.NotNull(VatNumberHelper.GetFormatForPrefix("NO"));
    }

    [Theory]
    [InlineData("DE 123 456 789", "DE", "123456789")]
    [InlineData("nl123456789b01", "NL", "123456789B01")]
    [InlineData("ATU12345678", "AT", "U12345678")]
    [InlineData("CHE-123.456.789 MWST", "CH", "E123456789MWST")]
    [InlineData("EL123456789", "GR", "123456789")]
    [InlineData("XI123456789", "GB", "123456789")]
    public void TryParse_WithPrefix_NormalisesAndResolvesCountry(string input, string countryCode, string number)
    {
        Assert.True(VatNumber.TryParse(input, out var vat));
        Assert.Equal(countryCode, vat!.CountryCode);
        Assert.Equal(number, vat.Number);
    }

    [Theory]
    [InlineData("DE12345678")]       // one digit short
    [InlineData("NL123456789A01")]   // missing the B
    [InlineData("AT12345678")]       // missing the U
    [InlineData("GR123456789")]      // Greece uses EL, not GR
    [InlineData("US123456789")]      // no VAT in the US
    [InlineData("")]
    [InlineData(null)]
    public void IsValid_RejectsMalformedNumbers(string? input)
    {
        Assert.False(VatNumber.IsValid(input));
    }

    [Fact]
    public void Country_IsValidVatNumber_AcceptsWithOrWithoutPrefix()
    {
        var de = Country.GetCountry("DE");

        Assert.True(de.IsValidVatNumber("DE123456789"));
        Assert.True(de.IsValidVatNumber("123456789"));
        Assert.False(de.IsValidVatNumber("FR12345678901"));
    }

    [Fact]
    public void Greece_UsesElPrefix()
    {
        var gr = Country.GetCountry("GR");

        Assert.Equal("EL", gr.VatNumberFormat!.Prefix);
        Assert.True(gr.IsValidVatNumber("EL123456789"));
    }

    [Fact]
    public void UnitedKingdom_AcceptsGbAndXi()
    {
        var gb = Country.GetCountry("GB");

        Assert.Equal("GB", gb.VatNumberFormat!.Prefix);
        Assert.True(gb.IsValidVatNumber("GB123456789"));
        Assert.True(gb.IsValidVatNumber("XI123456789"));
        Assert.True(gb.IsValidVatNumber("GD123"));
    }

    [Fact]
    public void IsEu_DistinguishesViesNumbers()
    {
        Assert.True(VatNumber.Parse("XI123456789").IsEu);
        Assert.False(VatNumber.Parse("GB123456789").IsEu);
        Assert.True(VatNumber.Parse("FR12345678901").IsEu);
    }

    [Fact]
    public void Parse_Invalid_Throws()
    {
        Assert.Throws<FormatException>(() => VatNumber.Parse("DE1"));
    }

    [Fact]
    public void Country_WithoutVatFormat_ReturnsNull()
    {
        Assert.Null(Country.GetCountry("US").VatNumberFormat);
        Assert.False(Country.GetCountry("US").IsValidVatNumber("123456789"));
    }

    [Fact]
    public void TryParse_ForCountry_RejectsAForeignPrefix()
    {
        Assert.False(VatNumber.TryParse("DE123456789", "FR", out _));
        Assert.True(VatNumber.TryParse("FR12345678901", "FR", out var prefixed));
        Assert.Equal("FR12345678901", prefixed!.ToString());
        Assert.True(VatNumber.TryParse("12345678901", "FR", out var bare));
        Assert.Equal("FR12345678901", bare!.ToString());
    }

    [Fact]
    public void Parse_RejectsATrailingNewline()
    {
        Assert.False(VatNumber.IsValid("DE123456789\n"));
        Assert.True(VatNumber.IsValid("DE123456789"));
    }

    [Fact]
    public void Parse_RejectsNonAsciiDigits()
    {
        Assert.False(VatNumber.IsValid("DE\u0661\u0662\u0663\u0664\u0665\u0666\u0667\u0668\u0669"));
    }
}
