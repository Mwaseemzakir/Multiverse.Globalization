namespace Multiverse.Globalization.UnitTests.Holidays;

public class HolidayDataCorrectionTests
{
    // ── US: Juneteenth ──────────────────────────────────────────────

    [Fact]
    public void UnitedStates_Juneteenth_IsFederalHolidayFrom2021()
    {
        var us = Country.GetCountry("US");

        Assert.True(us.IsHoliday(new DateTime(2025, 6, 19)));
        Assert.DoesNotContain(us.GetHolidays(2020), h => h.Name.StartsWith("Juneteenth", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(2021, 6, 18)] // Saturday → Friday
    [InlineData(2022, 6, 20)] // Sunday → Monday
    public void UnitedStates_Juneteenth_FollowsFederalObservanceRule(int year, int month, int day)
    {
        Assert.True(Country.GetCountry("US").IsHoliday(new DateTime(year, month, day)));
    }

    // ── Australia & New Zealand: King's Birthday ─────────────────────

    [Fact]
    public void Australia_SovereignsBirthday_RenamedFrom2023()
    {
        var au = Country.GetCountry("AU");

        Assert.Contains(au.GetHolidays(2022), h => h.Name == "Queen's Birthday" && h.Date == new DateTime(2022, 6, 13));
        Assert.Contains(au.GetHolidays(2024), h => h.Name == "King's Birthday" && h.Date == new DateTime(2024, 6, 10));
        Assert.DoesNotContain(au.GetHolidays(2024), h => h.Name == "Queen's Birthday");
    }

    [Fact]
    public void Australia_WesternAustralia_ObservesInSeptemberNotJune()
    {
        var wa = Country.GetCountry("AU").GetHolidayCalendar("WA");

        Assert.False(wa.IsHoliday(new DateTime(2024, 6, 10)));
        Assert.True(wa.IsHoliday(new DateTime(2024, 9, 23)));
        Assert.True(wa.IsHoliday(new DateTime(2025, 9, 29)));
        Assert.True(wa.IsHoliday(new DateTime(2023, 9, 25)));
        Assert.All(wa.RegionalHolidays, h => Assert.True(h.IsEstimated));
    }

    [Fact]
    public void Australia_Queensland_ObservesInOctoberNotJune()
    {
        var qld = Country.GetCountry("AU").GetHolidayCalendar("QLD");

        Assert.False(qld.IsHoliday(new DateTime(2024, 6, 10)));
        Assert.True(qld.IsHoliday(new DateTime(2024, 10, 7)));
        Assert.Contains(qld.GetHolidays(2015), h => h.Name == "Queen's Birthday" && h.Date == new DateTime(2015, 6, 8));
    }

    [Fact]
    public void Australia_NewSouthWales_KeepsNationalJuneDate()
    {
        Assert.True(Country.GetCountry("AU").GetHolidayCalendar("NSW").IsHoliday(new DateTime(2024, 6, 10)));
    }

    [Fact]
    public void NewZealand_KingsBirthday2024()
    {
        var nz = Country.GetCountry("NZ");

        Assert.Contains(nz.GetHolidays(2024), h => h.Name == "King's Birthday" && h.Date == new DateTime(2024, 6, 3));
        Assert.Contains(nz.GetHolidays(2022), h => h.Name == "Queen's Birthday");
    }

    // ── Switzerland: cantonal exceptions ─────────────────────────────

    [Fact]
    public void Switzerland_GoodFriday_NotObservedInTicinoOrValais()
    {
        var ch = Country.GetCountry("CH");
        var goodFriday = new DateTime(2025, 4, 18);

        Assert.True(ch.IsHoliday(goodFriday));
        Assert.True(ch.GetHolidayCalendar("ZH").IsHoliday(goodFriday));
        Assert.False(ch.GetHolidayCalendar("TI").IsHoliday(goodFriday));
        Assert.False(ch.GetHolidayCalendar("VS").IsHoliday(goodFriday));
    }

    [Fact]
    public void Switzerland_Valais_ObservesNoEasterCycleMondays()
    {
        var ch = Country.GetCountry("CH");
        var easterMonday = new DateTime(2025, 4, 21);
        var whitMonday = new DateTime(2025, 6, 9);

        Assert.True(ch.GetHolidayCalendar("TI").IsHoliday(easterMonday));
        Assert.False(ch.GetHolidayCalendar("VS").IsHoliday(easterMonday));
        Assert.False(ch.GetHolidayCalendar("VS").IsHoliday(whitMonday));
        Assert.True(ch.GetHolidayCalendar("VS").IsHoliday(new DateTime(2025, 5, 29))); // Ascension still observed
    }

    [Fact]
    public void ExcludedNationalHolidays_AreExposed()
    {
        var valais = Country.GetCountry("CH").GetHolidayCalendar("VS");

        Assert.Contains("Good Friday", valais.ExcludedNationalHolidays);
        Assert.Empty(Country.GetCountry("CH").HolidayCalendar.ExcludedNationalHolidays);
    }

    [Fact]
    public void EveryExclusion_NamesARealNationalHolidayOfAKnownSubdivision()
    {
        foreach (var (code, names) in RegionalHolidayHelper.Exclusions)
        {
            var country = Country.GetCountry(code.Substring(0, 2));
            Assert.Contains(country.Subdivisions, s => s.Code == code);

            var national = country.MovableHolidays.Select(h => h.Name).Concat(country.Holidays.Select(h => h.Name)).ToHashSet();
            Assert.All(names, name => Assert.Contains(name, national));
        }
    }
}
