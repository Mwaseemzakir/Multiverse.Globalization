using Multiverse.Globalization.Astronomy;

namespace Multiverse.Globalization.UnitTests.Holidays;

/// <summary>
/// Hindu and Buddhist holidays, checked against published holiday lists (officeholidays.com
/// for India 2015–2027, Singapore 2015–2027, and Sri Lanka 2023–2027; the Indian Central
/// Government date for Diwali 2015).
/// </summary>
public class HinduBuddhistHolidayTests
{
    // ── Astronomy ───────────────────────────────────────────────────

    [Theory]
    [InlineData(2025, 1, 13, 22, 27)]
    [InlineData(2025, 5, 12, 16, 56)]
    [InlineData(2025, 12, 4, 23, 14)]
    public void NextFullMoon_MatchesPublishedTimeToTheMinute(int year, int month, int day, int hour, int minute)
    {
        var expected = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc);
        var actual = LunarPhases.NextFullMoon(expected.AddDays(-5));

        Assert.InRange((actual - expected).TotalMinutes, -2, 2);
    }

    [Fact]
    public void NextNewMoon_MatchesPublishedTime()
    {
        var expected = new DateTime(2025, 1, 29, 12, 36, 0, DateTimeKind.Utc);
        var actual = LunarPhases.NextNewMoon(new DateTime(2025, 1, 20, 0, 0, 0, DateTimeKind.Utc));

        Assert.InRange((actual - expected).TotalMinutes, -2, 2);
    }

    [Fact]
    public void GetTithi_IsPurnimaAtFullMoonAndAmavasyaBeforeNewMoon()
    {
        var fullMoon = LunarPhases.NextFullMoon(new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc));
        var newMoon = LunarPhases.NextNewMoon(new DateTime(2025, 5, 1, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(15, HinduCalendar.GetTithi(fullMoon.AddHours(-1)));
        Assert.Equal(16, HinduCalendar.GetTithi(fullMoon.AddHours(1)));
        Assert.Equal(30, HinduCalendar.GetTithi(newMoon.AddHours(-1)));
        Assert.Equal(1, HinduCalendar.GetTithi(newMoon.AddHours(1)));
    }

    [Fact]
    public void GetMonths_2023_HasIntercalaryShravana()
    {
        var months = HinduCalendar.GetMonths(2023);
        var adhika = Assert.Single(months, m => m.IsAdhika);

        Assert.Equal(HinduMonth.Shravana, adhika.Month);
        Assert.Equal(new DateTime(2023, 7, 17), adhika.StartUtc.Date);
        Assert.Contains(months, m => m.Month == HinduMonth.Shravana && !m.IsAdhika);
    }

    [Fact]
    public void GetMonths_2025_HasNoIntercalaryMonth()
    {
        Assert.DoesNotContain(HinduCalendar.GetMonths(2025), m => m.IsAdhika);
    }

    // ── India ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("2015-03-06")] [InlineData("2016-03-24")] [InlineData("2017-03-13")] [InlineData("2018-03-02")]
    [InlineData("2019-03-21")] [InlineData("2020-03-10")] [InlineData("2021-03-29")] [InlineData("2022-03-18")]
    [InlineData("2023-03-08")] [InlineData("2024-03-25")] [InlineData("2025-03-14")] [InlineData("2026-03-04")]
    [InlineData("2027-03-22")]
    public void India_Holi(string date) => AssertHoliday("IN", "Holi", date);

    [Theory]
    [InlineData("2015-05-04")] [InlineData("2016-05-21")] [InlineData("2017-05-10")] [InlineData("2018-04-30")]
    [InlineData("2019-05-18")] [InlineData("2020-05-07")] [InlineData("2021-05-26")] [InlineData("2022-05-16")]
    [InlineData("2023-05-05")] [InlineData("2024-05-23")] [InlineData("2025-05-12")] [InlineData("2026-05-01")]
    [InlineData("2027-05-20")]
    public void India_BuddhaPurnima(string date) => AssertHoliday("IN", "Buddha Purnima", date);

    [Theory]
    [InlineData("2015-10-22")] [InlineData("2016-10-11")] [InlineData("2017-09-30")] [InlineData("2018-10-19")]
    [InlineData("2019-10-08")] [InlineData("2020-10-25")] [InlineData("2021-10-15")] [InlineData("2022-10-05")]
    [InlineData("2023-10-24")] [InlineData("2024-10-12")] [InlineData("2025-10-02")] [InlineData("2026-10-20")]
    [InlineData("2027-10-09")]
    public void India_Dussehra(string date) => AssertHoliday("IN", "Dussehra", date);

    [Theory]
    [InlineData("2015-11-11")] [InlineData("2016-10-30")] [InlineData("2017-10-19")] [InlineData("2018-11-07")]
    [InlineData("2019-10-27")] [InlineData("2020-11-14")] [InlineData("2021-11-04")] [InlineData("2022-10-24")]
    [InlineData("2023-11-12")] [InlineData("2024-10-31")] [InlineData("2025-10-20")] [InlineData("2026-11-08")]
    [InlineData("2027-10-29")]
    public void India_Diwali(string date) => AssertHoliday("IN", "Diwali", date);

    [Fact]
    public void India_Diwali_IsNotAWorkingDay()
    {
        Assert.False(Country.GetCountry("IN").IsWorkingDay(new DateTime(2025, 10, 20)));
    }

    [Fact]
    public void India_IndicRules_AreEstimated()
    {
        var india = Country.GetCountry("IN").MovableHolidays;

        Assert.All(new[] { "Holi", "Diwali", "Dussehra", "Buddha Purnima" },
            name => Assert.True(india.Single(h => h.Name == name).IsEstimated));
    }

    // ── Tamil Deepavali ─────────────────────────────────────────────

    [Theory]
    [InlineData("2015-11-10")] [InlineData("2016-10-29")] [InlineData("2017-10-18")] [InlineData("2018-11-06")]
    [InlineData("2019-10-27")] [InlineData("2020-11-14")] [InlineData("2021-11-04")] [InlineData("2022-10-24")]
    [InlineData("2023-11-12")] [InlineData("2024-10-31")] [InlineData("2025-10-20")] [InlineData("2026-11-08")]
    [InlineData("2027-10-28")]
    public void Singapore_Deepavali_FollowsTamilReckoning(string date) => AssertHoliday("SG", "Deepavali", date);

    [Theory]
    [InlineData("2023-11-12")] [InlineData("2024-10-31")] [InlineData("2025-10-20")] [InlineData("2026-11-08")]
    [InlineData("2027-10-28")]
    public void SriLanka_Deepavali(string date) => AssertHoliday("LK", "Deepavali", date);

    [Fact]
    public void Singapore_DeepavaliOnSunday_IsObservedMonday()
    {
        // 8 November 2026 is a Sunday.
        Assert.True(Country.GetCountry("SG").IsHoliday(new DateTime(2026, 11, 9)));
    }

    // ── Vesak ───────────────────────────────────────────────────────

    [Theory]
    [InlineData("2015-06-01")] [InlineData("2016-05-21")] [InlineData("2017-05-10")] [InlineData("2018-05-29")]
    [InlineData("2019-05-19")] [InlineData("2020-05-07")] [InlineData("2021-05-26")] [InlineData("2022-05-15")]
    [InlineData("2023-06-02")] [InlineData("2024-05-22")] [InlineData("2025-05-12")] [InlineData("2026-05-31")]
    [InlineData("2027-05-20")]
    public void Singapore_Vesak(string date) => AssertHoliday("SG", "Vesak Day", date);

    // ── Sri Lanka Poya ──────────────────────────────────────────────

    public static IEnumerable<object[]> PublishedPoyaDays => new[]
    {
        "2023-01-06", "2023-02-05", "2023-03-06", "2023-04-05", "2023-05-05", "2023-06-03", "2023-07-03",
        "2023-08-01", "2023-08-30", "2023-09-29", "2023-10-28", "2023-11-26", "2023-12-26",
        "2024-01-25", "2024-02-23", "2024-03-24", "2024-04-23", "2024-05-23", "2024-06-21", "2024-07-20",
        "2024-08-19", "2024-09-17", "2024-10-17", "2024-11-15", "2024-12-14",
        "2025-01-13", "2025-02-12", "2025-03-13", "2025-04-12", "2025-05-12", "2025-06-10", "2025-07-10",
        "2025-08-08", "2025-09-07", "2025-10-06", "2025-11-05", "2025-12-04",
        "2026-01-03", "2026-02-01", "2026-03-02", "2026-04-01", "2026-05-30", "2026-06-29", "2026-07-29",
        "2026-08-27", "2026-09-26", "2026-10-25", "2026-11-24", "2026-12-23",
        "2027-01-22", "2027-02-20", "2027-03-22", "2027-04-20", "2027-05-19", "2027-06-18", "2027-07-18",
        "2027-08-16", "2027-09-15", "2027-10-15", "2027-11-13", "2027-12-13",
    }.Select(d => new object[] { d });

    [Theory]
    [MemberData(nameof(PublishedPoyaDays))]
    public void SriLanka_PublishedPoyaDay_IsAHoliday(string date)
    {
        var day = DateTime.Parse(date);

        Assert.Contains(Country.GetCountry("LK").GetHolidaysOn(day), h => h.Name.EndsWith("Full Moon Poya Day", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(2024, 12)]
    [InlineData(2025, 12)]
    [InlineData(2027, 12)]
    [InlineData(2023, 13)]
    public void SriLanka_PoyaCountPerYear(int year, int expected)
    {
        var poyas = Country.GetCountry("LK").GetHolidays(year)
            .Count(h => h.Name.EndsWith("Full Moon Poya Day", StringComparison.Ordinal) && !h.Name.StartsWith("Day after", StringComparison.Ordinal));

        Assert.Equal(expected, poyas);
    }

    [Theory]
    [InlineData(2023, "2023-05-05")]
    [InlineData(2024, "2024-05-23")]
    [InlineData(2025, "2025-05-12")]
    [InlineData(2026, "2026-05-30")]
    [InlineData(2027, "2027-05-19")]
    public void SriLanka_VesakAndTheDayAfter(int year, string vesak)
    {
        var holidays = Country.GetCountry("LK").GetHolidays(year);
        var date = DateTime.Parse(vesak);

        Assert.Equal(date, holidays.Single(h => h.Name == "Vesak Full Moon Poya Day").Date);
        Assert.Equal(date.AddDays(1), holidays.Single(h => h.Name == "Day after Vesak Full Moon Poya Day").Date);
    }

    [Fact]
    public void SriLanka_2023_NamesTheExtraPoyaAsPublished()
    {
        var holidays = Country.GetCountry("LK").GetHolidays(2023);

        Assert.Equal(new DateTime(2023, 8, 1), holidays.Single(h => h.Name == "Nikini Full Moon Poya Day").Date);
        Assert.Equal(new DateTime(2023, 8, 30), holidays.Single(h => h.Name == "Adhi Full Moon Poya Day").Date);
    }

    [Fact]
    public void SriLanka_PoyaIsNotAWorkingDay()
    {
        Assert.False(Country.GetCountry("LK").IsWorkingDay(new DateTime(2025, 6, 10)));
    }

    [Fact]
    public void SriLanka_FuturePoyaDays_AreComputed()
    {
        var poyas = Country.GetCountry("LK").GetHolidays(2035)
            .Where(h => h.Name.EndsWith("Full Moon Poya Day", StringComparison.Ordinal) && !h.Name.StartsWith("Day after", StringComparison.Ordinal))
            .ToList();

        Assert.InRange(poyas.Count, 12, 13);
        Assert.All(poyas, p => Assert.True(p.IsEstimated));
    }

    private static void AssertHoliday(string country, string name, string date)
    {
        var expected = DateTime.Parse(date);
        var occurrence = Country.GetCountry(country).GetHolidays(expected.Year).SingleOrDefault(h => h.Name == name);

        Assert.True(occurrence is not null, $"{country} has no '{name}' in {expected.Year}.");
        Assert.Equal(expected, occurrence!.Date);
    }
}
