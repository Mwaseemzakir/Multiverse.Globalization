using Multiverse.Globalization.Banking;

namespace Multiverse.Globalization.UnitTests.Banking;

public class IbanTests
{
    /// <summary>One SWIFT-registry example per registered country.</summary>
    private static readonly string[] RegistryExamples =
    [
        "AD1200012030200359100100",
        "AE070331234567890123456",
        "AL47212110090000000235698741",
        "AT611904300234573201",
        "AZ21NABZ00000000137010001944",
        "BA391290079401028494",
        "BE68539007547034",
        "BG80BNBG96611020345678",
        "BH67BMAG00001299123456",
        "BI4210000100010000332045181",
        "BR1800360305000010009795493C1",
        "BY13NBRB3600900000002Z00AB00",
        "CH9300762011623852957",
        "CR05015202001026284066",
        "CY17002001280000001200527600",
        "CZ6508000000192000145399",
        "DE89370400440532013000",
        "DJ2100010000000154000100186",
        "DK5000400440116243",
        "DO28BAGR00000001212453611324",
        "EE382200221020145685",
        "EG380019000500000000263180002",
        "ES9121000418450200051332",
        "FI2112345600000785",
        "FK88SC123456789012",
        "FO6264600001631634",
        "FR1420041010050500013M02606",
        "GB29NWBK60161331926819",
        "GE29NB0000000101904917",
        "GI75NWBK000000007099453",
        "GL8964710001000206",
        "GR1601101250000000012300695",
        "GT82TRAJ01020000001210029690",
        "HN88CABF00000000000250005469",
        "HR1210010051863000160",
        "HU42117730161111101800000000",
        "IE29AIBK93115212345678",
        "IL620108000000099999999",
        "IQ98NBIQ850123456789012",
        "IS140159260076545510730339",
        "IT60X0542811101000000123456",
        "JO94CBJO0010000000000131000302",
        "KW81CBKU0000000000001234560101",
        "KZ86125KZT5004100100",
        "LB62099900000001001901229114",
        "LC55HEMM000100010012001200023015",
        "LI21088100002324013AA",
        "LT121000011101001000",
        "LU280019400644750000",
        "LV80BANK0000435195001",
        "LY83002048000020100120361",
        "MC5811222000010123456789030",
        "MD24AG000225100013104168",
        "ME25505000012345678951",
        "MK07250120000058984",
        "MN121234123456789123",
        "MR1300020001010000123456753",
        "MT84MALT011000012345MTLCAST001S",
        "MU17BOMM0101101030300200000MUR",
        "NI45BAPR00000013000003558124",
        "NL91ABNA0417164300",
        "NO9386011117947",
        "OM810180000001299123456",
        "PK36SCBL0000001123456702",
        "PL61109010140000071219812874",
        "PS92PALS000000000400123456702",
        "PT50000201231234567890154",
        "QA58DOHB00001234567890ABCDEFG",
        "RO49AAAA1B31007593840000",
        "RS35260005601001611379",
        "RU0304452522540817810538091310419",
        "SA0380000000608010167519",
        "SC18SSCB11010000000000001497USD",
        "SD2129010501234001",
        "SE4550000000058398257466",
        "SI56263300012039086",
        "SK3112000000198742637541",
        "SM86U0322509800000000270100",
        "SO211000001001000100141",
        "ST68000100010051845310112",
        "SV62CENR00000000000000700025",
        "TL380080012345678910157",
        "TN5910006035183598478831",
        "TR330006100519786457841326",
        "UA213223130000026007233566001",
        "VA59001123000012345678",
        "VG96VPVG0000012345678901",
        "XK051212012345678906",
        "YE15CBYE0001018861234567891234",
    ];

    public static IEnumerable<object[]> Examples => RegistryExamples.Select(e => new object[] { e });

    [Theory]
    [MemberData(nameof(Examples))]
    public void RegistryExample_IsValid(string example)
    {
        Assert.Equal(IbanError.None, Iban.Validate(example));
    }

    [Fact]
    public void EveryRegistryEntry_HasAnExample()
    {
        var covered = RegistryExamples.Select(e => e.Substring(0, 2)).ToHashSet();

        Assert.All(IbanHelper.All.Keys, code => Assert.Contains(code, covered));
    }

    [Fact]
    public void EveryRegistryEntry_BbanStructureMatchesLength()
    {
        foreach (var format in IbanHelper.All.Values)
        {
            var total = System.Text.RegularExpressions.Regex.Matches(format.BbanStructure, @"(\d+)!")
                .Cast<System.Text.RegularExpressions.Match>()
                .Sum(m => int.Parse(m.Groups[1].Value));

            Assert.True(total == format.BbanLength, $"{format.CountryCode}: structure sums to {total}, BBAN length is {format.BbanLength}.");
        }
    }

    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("de89370400440532013000")]
    [InlineData("  DE89370400440532013000  ")]
    [InlineData("IBAN DE89 3704 0044 0532 0130 00")]
    public void Parse_AcceptsPrintFormatCaseAndLabel(string input)
    {
        Assert.Equal("DE89370400440532013000", Iban.Parse(input).Value);
    }

    [Theory]
    [InlineData(null, IbanError.Empty)]
    [InlineData("   ", IbanError.Empty)]
    [InlineData("DE89-3704-0044", IbanError.InvalidCharacters)]
    [InlineData("US12345678901234567890", IbanError.UnsupportedCountry)]
    [InlineData("1234", IbanError.UnsupportedCountry)]
    [InlineData("DE8937040044053201300", IbanError.InvalidLength)]
    [InlineData("DE89370400440532013001", IbanError.InvalidChecksum)]
    [InlineData("DE8937040044053201300A", IbanError.InvalidStructure)]
    [InlineData("DEXX370400440532013000", IbanError.InvalidChecksum)]
    public void Validate_ReportsTheReason(string? input, IbanError expected)
    {
        Assert.Equal(expected, Iban.Validate(input));
    }

    [Fact]
    public void Parse_Invalid_ThrowsWithReason()
    {
        var ex = Assert.Throws<FormatException>(() => Iban.Parse("DE89370400440532013001"));

        Assert.Contains("InvalidChecksum", ex.Message);
    }

    [Fact]
    public void Iban_ExposesParts()
    {
        var iban = Iban.Parse("GB29NWBK60161331926819");

        Assert.Equal("GB", iban.CountryCode);
        Assert.Equal("29", iban.CheckDigits);
        Assert.Equal("NWBK60161331926819", iban.Bban);
        Assert.Equal("GB29 NWBK 6016 1331 9268 19", iban.ToPrintFormat());
        Assert.Equal("GB", iban.Country!.Alpha2Code);
        Assert.Equal(22, iban.Format.Length);
    }

    [Fact]
    public void Kosovo_HasNoCountryRecord()
    {
        Assert.Null(Iban.Parse("XK051212012345678906").Country);
    }

    [Fact]
    public void Equality_IsByElectronicValue()
    {
        Assert.Equal(Iban.Parse("DE89 3704 0044 0532 0130 00"), Iban.Parse("DE89370400440532013000"));
    }

    [Fact]
    public void Country_IsValidIban_RequiresMatchingCountry()
    {
        Assert.True(Country.GetCountry("DE").IsValidIban("DE89370400440532013000"));
        Assert.False(Country.GetCountry("FR").IsValidIban("DE89370400440532013000"));
    }

    [Fact]
    public void Country_UsesIban()
    {
        Assert.True(Country.GetCountry("PK").UsesIban);
        Assert.Equal(24, Country.GetCountry("PK").IbanFormat!.Length);
        Assert.False(Country.GetCountry("US").UsesIban);
        Assert.Null(Country.GetCountry("US").IbanFormat);
    }
}
