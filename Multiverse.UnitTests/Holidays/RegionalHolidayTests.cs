namespace Multiverse.Globalization.UnitTests.Holidays;

public class RegionalHolidayTests
{
    [Fact]
    public void EveryRegionalKey_IsAKnownSubdivision()
    {
        foreach (var code in RegionalHolidayHelper.All.Keys)
        {
            var country = Country.GetCountry(code.Substring(0, 2));
            Assert.Contains(country.Subdivisions, s => s.Code == code);
        }
    }

    [Fact]
    public void Bavaria_CorpusChristi2025_IsHolidayButNotNationally()
    {
        var de = Country.GetCountry("DE");
        var corpusChristi = new DateTime(2025, 6, 19);

        Assert.True(de.GetHolidayCalendar("DE-BY").IsHoliday(corpusChristi));
        Assert.False(de.IsHoliday(corpusChristi));
        Assert.False(de.GetHolidayCalendar("DE-BE").IsHoliday(corpusChristi));
    }

    [Fact]
    public void GetHolidayCalendar_AcceptsCodeWithoutCountryPrefix()
    {
        var de = Country.GetCountry("DE");

        Assert.Same(de.GetHolidayCalendar("DE-BY"), de.GetHolidayCalendar("by"));
    }

    [Fact]
    public void GetHolidayCalendar_UnknownCode_Throws()
    {
        var de = Country.GetCountry("DE");

        Assert.Throws<ArgumentException>(() => de.GetHolidayCalendar("XX"));
        Assert.Throws<ArgumentException>(() => de.GetHolidayCalendar("US-CA"));
        Assert.Throws<ArgumentNullException>(() => de.GetHolidayCalendar(" "));
    }

    [Fact]
    public void RegionalCalendar_IncludesNationalHolidays()
    {
        var bavaria = Country.GetCountry("DE").GetHolidayCalendar("DE-BY");

        Assert.True(bavaria.IsHoliday(new DateTime(2025, 10, 3)));   // German Unity Day
        Assert.True(bavaria.IsHoliday(new DateTime(2025, 1, 6)));    // Epiphany (regional)
    }

    [Fact]
    public void RegionalOccurrences_CarryTheirSubdivisionCode()
    {
        var holidays = Country.GetCountry("DE").GetHolidayCalendar("DE-BY").GetHolidays(2025);

        Assert.Equal("DE-BY", holidays.Single(h => h.Name == "Corpus Christi").SubdivisionCode);
        Assert.True(holidays.Single(h => h.Name == "Corpus Christi").IsRegional);
        Assert.False(holidays.Single(h => h.Name == "German Unity Day").IsRegional);
    }

    [Theory]
    [InlineData(2024, 11, 20)]
    [InlineData(2025, 11, 19)]
    [InlineData(2026, 11, 18)]
    public void Saxony_DayOfRepentanceAndPrayer_IsWednesdayBeforeNovember23(int year, int month, int day)
    {
        var saxony = Country.GetCountry("DE").GetHolidayCalendar("DE-SN");

        Assert.Contains(saxony.GetHolidays(year), h => h.Name == "Day of Repentance and Prayer" && h.Date == new DateTime(year, month, day));
    }

    [Fact]
    public void Hamburg_ReformationDay_OnlyFrom2018()
    {
        var hamburg = Country.GetCountry("DE").GetHolidayCalendar("DE-HH");

        Assert.DoesNotContain(hamburg.GetHolidays(2016), h => h.Name == "Reformation Day");
        Assert.True(hamburg.IsHoliday(new DateTime(2018, 10, 31)));
    }

    [Fact]
    public void Ontario_FamilyDay2025()
    {
        var ontario = Country.GetCountry("CA").GetHolidayCalendar("ON");

        Assert.True(ontario.IsHoliday(new DateTime(2025, 2, 17)));
        Assert.False(Country.GetCountry("CA").GetHolidayCalendar("QC").IsHoliday(new DateTime(2025, 2, 17)));
    }

    [Fact]
    public void Quebec_SaintJeanBaptiste()
    {
        Assert.True(Country.GetCountry("CA").GetHolidayCalendar("QC").IsHoliday(new DateTime(2025, 6, 24)));
    }

    [Fact]
    public void Massachusetts_PatriotsDay2025()
    {
        Assert.True(Country.GetCountry("US").GetHolidayCalendar("MA").IsHoliday(new DateTime(2025, 4, 21)));
    }

    [Fact]
    public void Texas_IndependenceDayOnSunday_IsNotMovedToAnotherDay()
    {
        // March 2, 2025 was a Sunday; Texas does not move a weekend state holiday.
        var texas = Country.GetCountry("US").GetHolidayCalendar("TX");

        Assert.False(texas.IsHoliday(new DateTime(2025, 3, 3)));
        Assert.True(texas.IsWorkingDay(new DateTime(2025, 3, 3)));
    }

    [Fact]
    public void Texas_ObservanceRule_DoesNotAffectTheNationalCalendar()
    {
        var us = Country.GetCountry("US");

        // Independence Day 2026 is a Saturday: the national rule observes it on Friday 3 July.
        Assert.Equal(HolidayObservanceRule.NearestWorkingDay, us.HolidayCalendar.ObservanceRule);
        Assert.True(us.HolidayCalendar.IsHoliday(new DateTime(2026, 7, 3)));
        Assert.Equal(HolidayObservanceRule.None, us.GetHolidayCalendar("TX").ObservanceRule);
        Assert.False(us.GetHolidayCalendar("TX").IsHoliday(new DateTime(2026, 7, 3)));
    }

    [Theory]
    [InlineData(2012, 2, 20, false)]
    [InlineData(2013, 2, 11, true)]
    [InlineData(2018, 2, 12, true)]
    [InlineData(2018, 2, 19, false)]
    [InlineData(2019, 2, 18, true)]
    [InlineData(2019, 2, 11, false)]
    public void BritishColumbia_FamilyDay_FollowsItsYearlyRule(int year, int month, int day, bool expected)
    {
        var bc = Country.GetCountry("CA").GetHolidayCalendar("BC");

        Assert.Equal(expected, bc.IsHoliday(new DateTime(year, month, day)));
    }

    [Fact]
    public void RegionalBusinessDays_SkipRegionalHoliday()
    {
        var de = Country.GetCountry("DE");

        // Wednesday 2025-06-18 + 1 working day: Thursday is Corpus Christi in Bavaria only.
        Assert.Equal(new DateTime(2025, 6, 19), de.AddBusinessDays(new DateTime(2025, 6, 18), 1));
        Assert.Equal(new DateTime(2025, 6, 20), de.GetHolidayCalendar("BY").AddBusinessDays(new DateTime(2025, 6, 18), 1));
    }

    [Fact]
    public void NationalCalendar_HasNoRegionalHolidays()
    {
        var calendar = Country.GetCountry("DE").HolidayCalendar;

        Assert.Null(calendar.Subdivision);
        Assert.Empty(calendar.RegionalHolidays);
        Assert.DoesNotContain(calendar.GetHolidays(2025), h => h.IsRegional);
    }

    // ── United Kingdom (dates from https://www.gov.uk/bank-holidays) ──

    private static DateTime[] ObservedDates(HolidayCalendar calendar, int year) =>
        calendar.GetHolidays(year).Where(h => h.Type != HolidayType.Observance).Select(h => h.ObservedDate).ToArray();

    [Fact]
    public void UnitedKingdom_NationalCalendar_IsEnglandAndWales2025()
    {
        var expected = new[]
        {
            new DateTime(2025, 1, 1), new DateTime(2025, 4, 18), new DateTime(2025, 4, 21), new DateTime(2025, 5, 5),
            new DateTime(2025, 5, 26), new DateTime(2025, 8, 25), new DateTime(2025, 12, 25), new DateTime(2025, 12, 26),
        };

        Assert.Equal(expected, ObservedDates(Country.GetCountry("GB").HolidayCalendar, 2025));
        Assert.DoesNotContain(Country.GetCountry("GB").GetHolidays(2025), h => h.Name.Contains("Patrick"));
    }

    [Fact]
    public void NorthernIreland_AddsStPatricksDayAndTheBoyne2025()
    {
        var expected = new[]
        {
            new DateTime(2025, 1, 1), new DateTime(2025, 3, 17), new DateTime(2025, 4, 18), new DateTime(2025, 4, 21),
            new DateTime(2025, 5, 5), new DateTime(2025, 5, 26),
            new DateTime(2025, 7, 14), // Battle of the Boyne: 12 July is a Saturday
            new DateTime(2025, 8, 25), new DateTime(2025, 12, 25), new DateTime(2025, 12, 26),
        };

        Assert.Equal(expected, ObservedDates(Country.GetCountry("GB").GetHolidayCalendar("GB-NIR"), 2025));
    }

    [Fact]
    public void Scotland_HasItsOwnBankHolidays2025()
    {
        var expected = new[]
        {
            new DateTime(2025, 1, 1), new DateTime(2025, 1, 2), new DateTime(2025, 4, 18), new DateTime(2025, 5, 5),
            new DateTime(2025, 5, 26),
            new DateTime(2025, 8, 4),  // first Monday of August, not the last
            new DateTime(2025, 12, 1), // St Andrew's Day: 30 November is a Sunday
            new DateTime(2025, 12, 25), new DateTime(2025, 12, 26),
        };

        var scotland = Country.GetCountry("GB").GetHolidayCalendar("SCT");

        Assert.Equal(expected, ObservedDates(scotland, 2025));
        Assert.Contains("Easter Monday", scotland.ExcludedNationalHolidays);
    }

    [Fact]
    public void Scotland_NewYearOnASaturday_SubstitutesBothDays()
    {
        // 2022: 1 January was a Saturday and 2 January a Sunday, so the days off were 3 and 4 January.
        var holidays = Country.GetCountry("GB").GetHolidayCalendar("GB-SCT").GetHolidays(2022);

        Assert.Equal(new DateTime(2022, 1, 3), holidays.Single(h => h.Name == "New Year's Day").ObservedDate);
        Assert.Equal(new DateTime(2022, 1, 4), holidays.Single(h => h.Name == "2nd January").ObservedDate);
    }
}
