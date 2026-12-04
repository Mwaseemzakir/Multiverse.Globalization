using System.Reflection;

namespace Multiverse.Globalization.UnitTests.Countries;

public class CountryNamesTests
{
    private static IEnumerable<(string Field, string Value)> NameConstants() =>
        typeof(CountryNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, (string)f.GetRawConstantValue()!));

    [Fact]
    public void EveryNameConstant_Should_BelongToExactlyOneCountry()
    {
        var countryNames = Country.GetAll()
            .Where(c => c.Name.Length > 0)
            .GroupBy(c => c.Name, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        Assert.NotEmpty(NameConstants());

        foreach (var (field, value) in NameConstants())
        {
            Assert.True(
                countryNames.TryGetValue(value, out var count),
                $"CountryNames.{field} (\"{value}\") is not the name of any country.");
            Assert.Equal(1, count);
        }
    }

    [Fact]
    public void EveryNameConstant_Should_ResolveThroughTheNameLookup()
    {
        foreach (var (field, value) in NameConstants())
            Assert.True(Country.IsValid(value), $"CountryNames.{field} (\"{value}\") does not resolve via Country.IsValid.");
    }

    [Fact]
    public void NameConstants_Should_BeUnique()
    {
        var values = NameConstants().Select(c => c.Value).ToList();

        Assert.Equal(values.Count, values.Distinct(StringComparer.Ordinal).Count());
    }
}
