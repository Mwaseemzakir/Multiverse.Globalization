namespace Multiverse.Globalization.UnitTests.Holidays;

public class LunarHolidayTests
{
    // ── Hijri conversion ────────────────────────────────────────────

    [Theory]
    [InlineData(2023, 4, 21)]
    [InlineData(2024, 4, 10)]
    [InlineData(2025, 3, 30)]
    [InlineData(2026, 3, 20)]
    public void FromHijri_EidAlFitr_MatchesSaudiAnnouncedDate(int year, int month, int day)
    {
        var dates = MovableHoliday.FromHijri(year, 10, 1);

        Assert.Equal([new DateTime(year, month, day)], dates);
    }

    [Theory]
    [InlineData(2023, 6, 28)]
    [InlineData(2024, 6, 16)]
    [InlineData(2025, 6, 6)]
    [InlineData(2026, 5, 27)]
    public void FromHijri_EidAlAdha_MatchesSaudiAnnouncedDate(int year, int month, int day)
    {
        var dates = MovableHoliday.FromHijri(year, 12, 10);

        Assert.Equal([new DateTime(year, month, day)], dates);
    }

    [Fact]
    public void FromHijri_YearWithTwoOccurrences_ReturnsBoth()
    {
        // Eid al-Fitr 1420 and 1421 both fell in the Gregorian year 2000.
        var dates = MovableHoliday.FromHijri(2000, 10, 1);

        Assert.Equal([new DateTime(2000, 1, 8), new DateTime(2000, 12, 27)], dates);
    }

    [Fact]
    public void FromHijri_OutsideUmmAlQuraRange_FallsBackToTabularCalendar()
    {
        Assert.Single(MovableHoliday.FromHijri(1850, 10, 1));
        Assert.Single(MovableHoliday.FromHijri(2100, 10, 1));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(13, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 31)]
    public void FromHijri_InvalidMonthOrDay_Throws(int month, int day)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MovableHoliday.FromHijri(2025, month, day));
    }

    // ── Chinese / Korean lunisolar conversion ──────────────────────

    [Theory]
    [InlineData(2023, 1, 22)]
    [InlineData(2024, 2, 10)]
    [InlineData(2025, 1, 29)]
    [InlineData(2026, 2, 17)]
    [InlineData(2027, 2, 6)]
    public void FromChineseLunar_NewYear_MatchesKnownDates(int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), MovableHoliday.FromChineseLunar(year, 1, 1));
    }

    [Theory]
    [InlineData(2023, 9, 29)]
    [InlineData(2024, 9, 17)]
    [InlineData(2025, 10, 6)]
    public void FromChineseLunar_MidAutumn_HandlesLeapMonths(int year, int month, int day)
    {
        // 2023 and 2025 both contain a leap month before the eighth month.
        Assert.Equal(new DateTime(year, month, day), MovableHoliday.FromChineseLunar(year, 8, 15));
    }

    [Fact]
    public void FromChineseLunar_NewYearsEve_IsDayBeforeNewYear()
    {
        Assert.Equal(new DateTime(2025, 1, 28), MovableHoliday.FromChineseLunar(2025, 1, 1, -1));
    }

    [Fact]
    public void FromChineseLunar_OutsideSupportedRange_ReturnsNull()
    {
        Assert.Null(MovableHoliday.FromChineseLunar(1850, 1, 1));
        Assert.Null(MovableHoliday.FromChineseLunar(2200, 1, 1));
    }

    [Theory]
    [InlineData(2023, 5, 27)]
    [InlineData(2024, 5, 15)]
    [InlineData(2025, 5, 5)]
    [InlineData(2026, 5, 24)]
    public void FromKoreanLunar_BuddhasBirthday_MatchesKnownDates(int year, int month, int day)
    {
        Assert.Equal(new DateTime(year, month, day), MovableHoliday.FromKoreanLunar(year, 4, 8));
    }

    [Fact]
    public void FromKoreanLunar_BeyondKoreanRange_FallsBackToChinese()
    {
        Assert.Equal(MovableHoliday.FromChineseLunar(2080, 1, 1), MovableHoliday.FromKoreanLunar(2080, 1, 1));
    }

    [Theory]
    [InlineData(2023, 5)]
    [InlineData(2024, 4)]
    [InlineData(2025, 4)]
    [InlineData(2026, 5)]
    public void ComputeQingming_MatchesKnownDates(int year, int day)
    {
        Assert.Equal(new DateTime(year, 4, day), MovableHoliday.ComputeQingming(year));
    }

    [Fact]
    public void ComputeQingming_OutsideSupportedRange_ReturnsNull()
    {
        Assert.Null(MovableHoliday.ComputeQingming(1999));
        Assert.Null(MovableHoliday.ComputeQingming(2100));
    }

    // ── Country data ────────────────────────────────────────────────

    [Fact]
    public void Pakistan_EidAlFitr2025_IsHolidayAndNotWorkingDay()
    {
        var pk = Country.GetCountry("PK");
        var eid = new DateTime(2025, 3, 30);

        Assert.True(pk.IsHoliday(eid));
        Assert.Contains(pk.GetHolidaysOn(eid), h => h.Name == "Eid al-Fitr" && h.IsEstimated);
        Assert.False(pk.IsWorkingDay(new DateTime(2025, 3, 31)));
    }

    [Fact]
    public void Pakistan_HasThreeDaysOfEidAlFitrAndEidAlAdha()
    {
        var holidays = Country.GetCountry("PK").GetHolidays(2025);

        Assert.Equal(3, holidays.Count(h => h.Name.StartsWith("Eid al-Fitr", StringComparison.Ordinal)));
        Assert.Equal(3, holidays.Count(h => h.Name.StartsWith("Eid al-Adha", StringComparison.Ordinal)));
    }

    [Fact]
    public void SaudiArabia_DayOfArafah2024_IsDayBeforeEidAlAdha()
    {
        var sa = Country.GetCountry("SA");
        var holidays = sa.GetHolidays(2024);

        Assert.Equal(new DateTime(2024, 6, 15), holidays.Single(h => h.Name == "Day of Arafah").Date);
        Assert.Equal(new DateTime(2024, 6, 16), holidays.Single(h => h.Name == "Eid al-Adha").Date);
    }

    [Fact]
    public void Country_YearWithTwoEids_ReportsBothOccurrences()
    {
        var eids = Country.GetCountry("EG").GetHolidays(2000).Where(h => h.Name == "Eid al-Fitr").ToList();

        Assert.Equal(2, eids.Count);
    }

    [Fact]
    public void China_SpringFestival2025_IncludesEveFromThatYear()
    {
        var holidays = Country.GetCountry("CN").GetHolidays(2025);

        Assert.Contains(holidays, h => h.Name == "Spring Festival Eve" && h.Date == new DateTime(2025, 1, 28));
        Assert.Contains(holidays, h => h.Name == "Spring Festival" && h.Date == new DateTime(2025, 1, 29));
        Assert.False(holidays.First(h => h.Name == "Spring Festival").IsEstimated);
    }

    [Fact]
    public void China_SpringFestival2024_HasNoEve()
    {
        Assert.DoesNotContain(Country.GetCountry("CN").GetHolidays(2024), h => h.Name == "Spring Festival Eve");
    }

    [Fact]
    public void China_QingmingAndDragonBoat2024()
    {
        var cn = Country.GetCountry("CN");

        Assert.True(cn.IsHoliday(new DateTime(2024, 4, 4)));
        Assert.True(cn.IsHoliday(new DateTime(2024, 6, 10)));
    }

    [Fact]
    public void SouthKorea_Chuseok2024_SpansThreeDays()
    {
        var kr = Country.GetCountry("KR");

        Assert.True(kr.IsHoliday(new DateTime(2024, 9, 16)));
        Assert.True(kr.IsHoliday(new DateTime(2024, 9, 17)));
        Assert.True(kr.IsHoliday(new DateTime(2024, 9, 18)));
    }

    [Fact]
    public void SouthKorea_BuddhasBirthday_NowResolves()
    {
        var buddha = Country.GetCountry("KR").MovableHolidays.Single(h => h.Name == "Buddha's Birthday");

        Assert.Equal(new DateTime(2025, 5, 5), buddha.GetDate(2025));
    }

    [Fact]
    public void HongKong_DayFollowingMidAutumn2024()
    {
        Assert.True(Country.GetCountry("HK").IsHoliday(new DateTime(2024, 9, 18)));
    }

    [Fact]
    public void Vietnam_Tet_IsFlaggedEstimated()
    {
        var tet = Country.GetCountry("VN").MovableHolidays.Single(h => h.Name == "Tết");

        Assert.True(tet.IsEstimated);
        Assert.Equal(new DateTime(2025, 1, 29), tet.GetDate(2025));
    }

    [Fact]
    public void Singapore_HasChineseNewYearAndHariRaya()
    {
        var sg = Country.GetCountry("SG");

        // Chinese New Year 2024 fell on Saturday and Sunday; Singapore took Monday and Tuesday off.
        Assert.True(sg.IsHoliday(new DateTime(2024, 2, 12)));
        Assert.True(sg.IsHoliday(new DateTime(2024, 2, 13)));
        Assert.True(sg.IsHoliday(new DateTime(2024, 4, 10)));
    }

    [Fact]
    public void Turkey_EidAlAdha_HasFourDays()
    {
        var holidays = Country.GetCountry("TR").GetHolidays(2025);

        Assert.Equal(4, holidays.Count(h => h.Name.StartsWith("Eid al-Adha", StringComparison.Ordinal)));
    }

    [Fact]
    public void ExistingEasterRules_AreNotEstimated()
    {
        Assert.All(Country.GetCountry("US").MovableHolidays, h => Assert.False(h.IsEstimated));
    }

    [Fact]
    public void IslamicRules_AreAllEstimated()
    {
        var islamic = MovableHolidayHelper.All.Values
            .SelectMany(list => list)
            .Where(h => h.Name.StartsWith("Eid al-", StringComparison.Ordinal));

        Assert.All(islamic, h => Assert.True(h.IsEstimated));
    }

    [Fact]
    public void BusinessDays_SkipEidInUae()
    {
        var ae = Country.GetCountry("AE");

        // Thursday 2024-04-04 + 3 working days: Fri Apr 5 is a working day in the UAE,
        // Sat/Sun weekend, and Eid al-Fitr 1–3 falls Wed Apr 10 – Fri Apr 12.
        Assert.Equal(new DateTime(2024, 4, 9), ae.AddBusinessDays(new DateTime(2024, 4, 4), 3));
        Assert.Equal(new DateTime(2024, 4, 15), ae.AddBusinessDays(new DateTime(2024, 4, 9), 1));
    }
}
