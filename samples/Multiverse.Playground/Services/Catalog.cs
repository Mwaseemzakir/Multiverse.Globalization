using System.Globalization;
using Multiverse.Globalization.Countries;

namespace Multiverse.Playground.Services;

/// <summary>Package data shaped the way the pages list it, computed once.</summary>
public static class Catalog
{
    /// <summary>Officially assigned countries, A to Z.</summary>
    public static IReadOnlyList<Country> CurrentCountries { get; } =
        Country.GetCurrent().OrderBy(c => c.Name, StringComparer.CurrentCulture).ToList();

    /// <summary>Regions that have at least one current country, A to Z.</summary>
    public static IReadOnlyList<string> Regions { get; } =
        CurrentCountries.Select(c => c.Region).Where(r => r.Length > 0).Distinct().Order().ToList();

    public static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public static string Number(double value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public static string Date(DateTime date) => date.ToString("ddd d MMM yyyy", CultureInfo.InvariantCulture);

    public static string ShortDate(DateTime date) => date.ToString("d MMM", CultureInfo.InvariantCulture);

    public static string Iso(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>"1.4 billion", "83.2 million", "38,000": readable at a glance.</summary>
    public static string Compact(long value) => value switch
    {
        >= 1_000_000_000 => (value / 1e9).ToString("0.#", CultureInfo.InvariantCulture) + " billion",
        >= 1_000_000 => (value / 1e6).ToString("0.#", CultureInfo.InvariantCulture) + " million",
        _ => Number(value),
    };

    /// <summary>What happens to a holiday that falls on a weekend, in words.</summary>
    public static string Observance(Multiverse.Globalization.Holidays.HolidayObservanceRule rule) => rule switch
    {
        Multiverse.Globalization.Holidays.HolidayObservanceRule.NextWorkingDay => "Moved to the next working day",
        Multiverse.Globalization.Holidays.HolidayObservanceRule.NearestWorkingDay => "Moved to the nearest working day",
        Multiverse.Globalization.Holidays.HolidayObservanceRule.NextWorkingDayIfSunday => "Moved to Monday if on a Sunday",
        _ => "Not moved",
    };

    /// <summary>Splits PascalCase enum names for display: NextWorkingDayIfSunday → "Next working day if Sunday".</summary>
    public static string Words(Enum value)
    {
        var name = value.ToString();
        var sb = new System.Text.StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (i > 0 && char.IsUpper(ch) && !char.IsUpper(name[i - 1]))
            {
                sb.Append(' ');
                // Keep proper nouns such as weekday names capitalised.
                var rest = name[i..];
                var keepCase = Enum.GetNames<DayOfWeek>().Any(d => rest.StartsWith(d, StringComparison.Ordinal));
                sb.Append(keepCase ? ch : char.ToLowerInvariant(ch));
            }
            else
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }
}
