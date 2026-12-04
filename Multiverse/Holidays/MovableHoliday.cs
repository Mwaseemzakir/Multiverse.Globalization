using System.Globalization;

namespace Multiverse.Globalization.Holidays;

/// <summary>
/// Represents a movable holiday whose date changes each year.
/// Movable holidays include Easter-based holidays, nth-weekday holidays (e.g. Thanksgiving),
/// and other holidays computed from rules rather than fixed dates.
/// </summary>
public sealed class MovableHoliday
{
    private readonly Func<int, IReadOnlyList<DateTime>> _datesCalculator;

    internal MovableHoliday(string name, HolidayType type, Func<int, DateTime?> dateCalculator)
        : this(name, type, WrapSingle(dateCalculator ?? throw new ArgumentNullException(nameof(dateCalculator))), isEstimated: false)
    {
    }

    internal MovableHoliday(
        string name,
        HolidayType type,
        Func<int, IReadOnlyList<DateTime>> datesCalculator,
        bool isEstimated)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentNullException(nameof(name));

        Name = name;
        Type = type;
        IsEstimated = isEstimated;
        _datesCalculator = datesCalculator ?? throw new ArgumentNullException(nameof(datesCalculator));
    }

    /// <summary>Holiday name, e.g. "Easter Sunday", "Thanksgiving".</summary>
    public string Name { get; }

    /// <summary>Category of the holiday.</summary>
    public HolidayType Type { get; }

    /// <summary>
    /// Whether the computed date is a calendar prediction rather than a fixed rule.
    /// <para>
    /// Islamic holidays begin on the sighting of the new moon and are confirmed by national
    /// authorities only days in advance, so the published date can differ from the computed
    /// Umm al-Qura date by a day. Lunisolar holidays observed outside China (e.g. Vietnamese
    /// Tết) can likewise differ by a day where the local meridian splits the new moon.
    /// Treat estimated dates as planning dates and confirm them against the official
    /// announcement where a one-day error matters.
    /// </para>
    /// </summary>
    public bool IsEstimated { get; }

    /// <summary>
    /// Computes the date of the holiday for the given year, or null if not applicable.
    /// Where the holiday occurs twice in one Gregorian year — an Islamic holiday drifts about
    /// eleven days earlier every year, so this happens roughly once every 33 years — this
    /// returns the first occurrence; use <see cref="GetDates"/> to get both.
    /// </summary>
    public DateTime? GetDate(int year)
    {
        var dates = GetDates(year);
        return dates.Count > 0 ? dates[0] : null;
    }

    /// <summary>
    /// Computes every date this holiday falls on in the given Gregorian year, in chronological
    /// order. Empty when the holiday does not occur that year or the year lies outside the range
    /// its calendar supports.
    /// </summary>
    public IReadOnlyList<DateTime> GetDates(int year) => _datesCalculator(year);

    /// <summary>
    /// Returns the date for the current year, or null if not applicable.
    /// </summary>
    public DateTime? Date => GetDate(DateTime.Today.Year);

    /// <summary>
    /// Checks if the given date falls on this movable holiday.
    /// </summary>
    public bool IsOnDate(DateTime date)
    {
        foreach (var holidayDate in GetDates(date.Year))
            if (holidayDate.Date == date.Date)
                return true;

        return false;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        var date = Date;
        return date.HasValue
            ? $"{Name} ({date.Value:MMM dd, yyyy})"
            : Name;
    }

    private static Func<int, IReadOnlyList<DateTime>> WrapSingle(Func<int, DateTime?> calculator)
    {
        return year =>
        {
            var date = calculator(year);
            return date.HasValue ? [date.Value.Date] : [];
        };
    }

    // ── Calculation Helpers ───────────────────────────────────────

    /// <summary>
    /// Computes Easter Sunday for a given year using the Anonymous Gregorian algorithm.
    /// Valid for years 1583–9999.
    /// </summary>
    public static DateTime ComputeEasterSunday(int year)
    {
        int a = year % 19;
        int b = year / 100;
        int c = year % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31;
        int day = ((h + l - 7 * m + 114) % 31) + 1;
        return new DateTime(year, month, day);
    }

    /// <summary>
    /// Returns the date of the Nth occurrence of a given day of week in a month.
    /// For example, NthWeekdayOfMonth(2026, 11, DayOfWeek.Thursday, 4) returns the 4th Thursday of November 2026 (Thanksgiving).
    /// </summary>
    public static DateTime NthWeekdayOfMonth(int year, int month, DayOfWeek dayOfWeek, int n)
    {
        var firstDay = new DateTime(year, month, 1);
        int daysUntil = ((int)dayOfWeek - (int)firstDay.DayOfWeek + 7) % 7;
        var firstOccurrence = firstDay.AddDays(daysUntil);
        return firstOccurrence.AddDays(7 * (n - 1));
    }

    /// <summary>
    /// Returns the last occurrence of a given day of week in a month.
    /// For example, LastWeekdayOfMonth(2026, 5, DayOfWeek.Monday) returns the last Monday of May 2026 (Memorial Day).
    /// </summary>
    public static DateTime LastWeekdayOfMonth(int year, int month, DayOfWeek dayOfWeek)
    {
        var lastDay = new DateTime(year, month, DateTime.DaysInMonth(year, month));
        int daysBack = ((int)lastDay.DayOfWeek - (int)dayOfWeek + 7) % 7;
        return lastDay.AddDays(-daysBack);
    }

    /// <summary>
    /// Returns the last occurrence of a given day of week on or before a specific date.
    /// For example, LastWeekdayBefore(2026, 5, 25, DayOfWeek.Monday) returns the Monday on or before May 25 (Victoria Day in Canada).
    /// </summary>
    public static DateTime LastWeekdayBefore(int year, int month, int dayOfMonth, DayOfWeek dayOfWeek)
    {
        var target = new DateTime(year, month, dayOfMonth);
        int daysBack = ((int)target.DayOfWeek - (int)dayOfWeek + 7) % 7;
        return target.AddDays(-daysBack);
    }

    // ── Lunar & Lunisolar Calendars ───────────────────────────────

    private static readonly UmAlQuraCalendar UmAlQura = new();
    private static readonly HijriCalendar TabularHijri = new();
    private static readonly ChineseLunisolarCalendar ChineseLunisolar = new();
    private static readonly KoreanLunisolarCalendar KoreanLunisolar = new();

    /// <summary>
    /// Returns the Gregorian dates in <paramref name="year"/> on which the given Islamic
    /// (Hijri) month and day fall. Usually one date; two in the years an Islamic holiday
    /// recurs within the same Gregorian year (e.g. Eid al-Fitr in 2000, on January 8 and
    /// December 27).
    /// <para>
    /// Uses the Umm al-Qura calendar — Saudi Arabia's official calendar and the closest
    /// arithmetic predictor of announced dates — for 1901–2076, and the tabular Hijri
    /// calendar outside that range. Countries that start months on a local moon sighting
    /// (Pakistan, Bangladesh, Morocco and others) frequently observe a day later.
    /// </para>
    /// </summary>
    /// <param name="year">Gregorian year.</param>
    /// <param name="hijriMonth">Hijri month, 1 (Muharram) to 12 (Dhu al-Hijjah).</param>
    /// <param name="hijriDay">Day of the Hijri month, 1–30.</param>
    public static IReadOnlyList<DateTime> FromHijri(int year, int hijriMonth, int hijriDay)
    {
        if (hijriMonth < 1 || hijriMonth > 12)
            throw new ArgumentOutOfRangeException(nameof(hijriMonth), "Hijri month must be between 1 and 12.");

        if (hijriDay < 1 || hijriDay > 30)
            throw new ArgumentOutOfRangeException(nameof(hijriDay), "Hijri day must be between 1 and 30.");

        Calendar calendar = year > 1900 && year < 2077 ? UmAlQura : TabularHijri;

        if (!TryGetYearBounds(calendar, year, out var first, out var last))
            return [];

        var dates = new List<DateTime>(2);

        for (var hijriYear = first; hijriYear <= last; hijriYear++)
        {
            try
            {
                if (hijriDay > calendar.GetDaysInMonth(hijriYear, hijriMonth))
                    continue;

                var date = calendar.ToDateTime(hijriYear, hijriMonth, hijriDay, 0, 0, 0, 0);

                if (date.Year == year)
                    dates.Add(date);
            }
            catch (ArgumentOutOfRangeException)
            {
                // The Hijri year straddles the edge of the calendar's supported range.
            }
        }

        return dates;
    }

    /// <summary>
    /// Returns the Gregorian date of a day in the Chinese lunisolar calendar, for the lunar
    /// year that begins in <paramref name="year"/>, or null when the date lies outside
    /// <paramref name="year"/> or the calendar's supported range (1901–2100).
    /// </summary>
    /// <param name="year">Gregorian year in which the lunar year begins.</param>
    /// <param name="lunarMonth">Lunar month, 1–12 (leap months are skipped).</param>
    /// <param name="lunarDay">Day of the lunar month, 1–30.</param>
    /// <param name="offsetDays">Days to add to the lunar date, e.g. -1 for New Year's Eve.</param>
    public static DateTime? FromChineseLunar(int year, int lunarMonth, int lunarDay, int offsetDays = 0)
        => FromLunisolar(ChineseLunisolar, year, lunarMonth, lunarDay, offsetDays);

    /// <summary>
    /// Returns the Gregorian date of a day in the Korean lunisolar calendar, which is
    /// reckoned on the Korean meridian and occasionally differs from the Chinese calendar by
    /// a day. Supported for lunar years 918–2050; falls back to the Chinese calendar beyond.
    /// </summary>
    /// <inheritdoc cref="FromChineseLunar(int, int, int, int)"/>
    public static DateTime? FromKoreanLunar(int year, int lunarMonth, int lunarDay, int offsetDays = 0)
        => FromLunisolar(KoreanLunisolar, year, lunarMonth, lunarDay, offsetDays)
           ?? FromLunisolar(ChineseLunisolar, year, lunarMonth, lunarDay, offsetDays);

    /// <summary>
    /// Computes the Qingming (Tomb-Sweeping) solar term — April 4 or 5 — using the standard
    /// approximation for 2001–2099. Returns null outside that range.
    /// </summary>
    public static DateTime? ComputeQingming(int year)
    {
        if (year < 2001 || year > 2099)
            return null;

        var y = year % 100;
        var day = (int)Math.Floor(y * 0.2422 + 4.81) - y / 4;
        return new DateTime(year, 4, day);
    }

    private static DateTime? FromLunisolar(
        EastAsianLunisolarCalendar calendar, int year, int lunarMonth, int lunarDay, int offsetDays)
    {
        if (lunarMonth < 1 || lunarMonth > 12)
            throw new ArgumentOutOfRangeException(nameof(lunarMonth), "Lunar month must be between 1 and 12.");

        if (lunarDay < 1 || lunarDay > 30)
            throw new ArgumentOutOfRangeException(nameof(lunarDay), "Lunar day must be between 1 and 30.");

        try
        {
            if (year < calendar.GetYear(calendar.MinSupportedDateTime) ||
                year > calendar.GetYear(calendar.MaxSupportedDateTime))
                return null;

            // A leap year carries a thirteenth month. GetLeapMonth reports its position, and
            // every regular month from that position onward is shifted one slot later.
            var leapMonth = calendar.GetLeapMonth(year);
            var monthIndex = leapMonth > 0 && lunarMonth >= leapMonth ? lunarMonth + 1 : lunarMonth;

            if (lunarDay > calendar.GetDaysInMonth(year, monthIndex))
                return null;

            var date = calendar.ToDateTime(year, monthIndex, lunarDay, 0, 0, 0, 0).AddDays(offsetDays);
            return date.Year == year ? date : null;
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static bool TryGetYearBounds(Calendar calendar, int year, out int first, out int last)
    {
        first = last = 0;
        var start = new DateTime(year, 1, 1);
        var end = new DateTime(year, 12, 31);

        if (start < calendar.MinSupportedDateTime || end > calendar.MaxSupportedDateTime)
            return false;

        first = calendar.GetYear(start);
        last = calendar.GetYear(end);
        return true;
    }
}
