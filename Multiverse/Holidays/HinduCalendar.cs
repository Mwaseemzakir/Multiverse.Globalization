using System.Collections.Concurrent;
using Multiverse.Globalization.Astronomy;

namespace Multiverse.Globalization.Holidays;

/// <summary>The twelve months of the Hindu lunisolar calendar.</summary>
public enum HinduMonth
{
    /// <summary>Chaitra (March–April).</summary>
    Chaitra,
    /// <summary>Vaishakha (April–May).</summary>
    Vaishakha,
    /// <summary>Jyeshtha (May–June).</summary>
    Jyeshtha,
    /// <summary>Ashadha (June–July).</summary>
    Ashadha,
    /// <summary>Shravana (July–August).</summary>
    Shravana,
    /// <summary>Bhadrapada (August–September).</summary>
    Bhadrapada,
    /// <summary>Ashvin (September–October).</summary>
    Ashvin,
    /// <summary>Kartika (October–November).</summary>
    Kartika,
    /// <summary>Margashirsha (November–December).</summary>
    Margashirsha,
    /// <summary>Pausha (December–January).</summary>
    Pausha,
    /// <summary>Magha (January–February).</summary>
    Magha,
    /// <summary>Phalguna (February–March).</summary>
    Phalguna
}

/// <summary>One lunar month of the Hindu calendar, from new moon to new moon (amanta reckoning).</summary>
public sealed class HinduLunarMonth
{
    internal HinduLunarMonth(HinduMonth month, bool isAdhika, double startJd, double endJd)
    {
        Month = month;
        IsAdhika = isAdhika;
        StartJd = startJd;
        EndJd = endJd;
    }

    /// <summary>The month's name.</summary>
    public HinduMonth Month { get; }

    /// <summary>
    /// Whether this is an intercalary (adhika) month — one with no solar ingress, inserted
    /// roughly every 33 months. Festivals fall in the regular (nija) month of the same name.
    /// </summary>
    public bool IsAdhika { get; }

    /// <summary>The new moon that begins the month (UTC).</summary>
    public DateTime StartUtc => Astro.FromJulianDay(StartJd);

    /// <summary>The new moon that ends the month (UTC).</summary>
    public DateTime EndUtc => Astro.FromJulianDay(EndJd);

    /// <summary>The full moon in the middle of the month (UTC).</summary>
    public DateTime FullMoonUtc => Astro.FromJulianDay(Astro.FindElongation(180, StartJd + Astro.SynodicMonth / 2));

    internal double StartJd { get; }

    internal double EndJd { get; }

    /// <inheritdoc/>
    public override string ToString() => $"{(IsAdhika ? "Adhika " : "")}{Month} ({StartUtc:yyyy-MM-dd} – {EndUtc:yyyy-MM-dd})";
}

/// <summary>
/// The Hindu lunisolar calendar computed astronomically: lunar days (tithis), months named by the
/// Sun's sidereal sign (Lahiri ayanamsa), and intercalary months.
/// <para>
/// Festival dates in this calendar depend on where and when a tithi is in effect — at sunrise,
/// at dusk, in the afternoon — so the same festival can fall on different days in different
/// traditions. Dates derived from it are estimates; see <see cref="MovableHoliday.IsEstimated"/>.
/// </para>
/// </summary>
public static class HinduCalendar
{
    private const double TithiDegrees = 12.0;
    private const double MeanElongationRate = 360.0 / Astro.SynodicMonth;

    /// <summary>
    /// The lunar day (tithi) in effect at an instant: 1–15 in the bright fortnight (Shukla
    /// Paksha, 15 = Purnima, full moon), 16–30 in the dark fortnight (Krishna Paksha,
    /// 30 = Amavasya, new moon).
    /// </summary>
    public static int GetTithi(DateTime utc)
        => (int)(LunarPhases.GetElongation(utc) / TithiDegrees) + 1;

    /// <summary>
    /// The lunar months beginning in a Gregorian year, in order, with intercalary months marked.
    /// Months are amanta — new moon to new moon — and named after the sidereal sign the Sun
    /// occupies at the starting new moon.
    /// </summary>
    public static IReadOnlyList<HinduLunarMonth> GetMonths(int year)
        => MonthsAround(year).Where(m => m.StartUtc.Year == year).ToList().AsReadOnly();

    private static readonly ConcurrentDictionary<int, List<HinduLunarMonth>> MonthsCache = new();

    /// <summary>Months starting from mid-November of the previous year to February of the next.</summary>
    internal static List<HinduLunarMonth> MonthsAround(int year) => MonthsCache.GetOrAdd(year, ComputeMonthsAround);

    private static List<HinduLunarMonth> ComputeMonthsAround(int year)
    {
        var newMoons = new List<double>();
        var jd = Astro.NextNewMoon(Astro.ToJulianDay(new DateTime(year - 1, 11, 15, 0, 0, 0, DateTimeKind.Utc)));
        var end = Astro.ToJulianDay(new DateTime(year + 1, 3, 1, 0, 0, 0, DateTimeKind.Utc));

        while (jd < end)
        {
            newMoons.Add(jd);
            jd = Astro.NextNewMoon(jd + 20);
        }

        var months = new List<HinduLunarMonth>(newMoons.Count);

        for (var i = 0; i + 1 < newMoons.Count; i++)
        {
            var sign = (int)(Astro.SiderealSunLongitude(newMoons[i]) / 30);
            var nextSign = (int)(Astro.SiderealSunLongitude(newMoons[i + 1]) / 30);

            // Meena (Pisces) at the starting new moon → Chaitra; Mesha → Vaishakha; and so on.
            var month = (HinduMonth)((sign + 1) % 12);

            // No solar ingress during the month: it is intercalary and repeats the next name.
            var isAdhika = sign == nextSign;

            months.Add(new HinduLunarMonth(month, isAdhika, newMoons[i], newMoons[i + 1]));
        }

        return months;
    }

    // ── Festival day selection ──────────────────────────────────────

    /// <summary>Where a festival's day is reckoned.</summary>
    internal readonly struct Place(double latitude, double longitude, double utcOffsetHours)
    {
        public double Latitude { get; } = latitude;
        public double Longitude { get; } = longitude;
        public double UtcOffsetHours { get; } = utcOffsetHours;

        public static Place NewDelhi { get; } = new(28.6139, 77.2090, 5.5);
        public static Place Colombo { get; } = new(6.9271, 79.8612, 5.5);
        public static Place Kathmandu { get; } = new(27.7172, 85.3240, 5.75);
        public static Place Dhaka { get; } = new(23.8103, 90.4125, 6.0);
        public static Place Chennai { get; } = new(13.0827, 80.2707, 5.5);
    }

    /// <summary>The part of the day during which a festival's tithi must be in effect.</summary>
    internal enum DayRule
    {
        /// <summary>The tithi current at sunrise (udaya tithi) — most festivals.</summary>
        Sunrise,

        /// <summary>The tithi current at dusk, sunset to 2 h 24 min after (pradosh) — Diwali, Holika Dahan.</summary>
        Pradosh,

        /// <summary>The tithi current in the fourth fifth of daylight (aparahna) — Vijayadashami.</summary>
        Aparahna,

        /// <summary>The local date on which the tithi begins — Sri Lankan Poya days.</summary>
        TithiStart,

        /// <summary>
        /// Holika Dahan: the evening (sunset to midnight) on which the full-moon tithi is in effect
        /// after Bhadra — the inauspicious first half of the tithi — has passed. When no evening
        /// qualifies, the day the tithi ends.
        /// </summary>
        BhadraFreeEvening,

        /// <summary>
        /// The tithi current at dawn (arunodaya, 96 minutes before sunrise) — the Tamil
        /// Deepavali, Naraka Chaturdashi, observed with a pre-dawn oil bath.
        /// </summary>
        Arunodaya,

        /// <summary>
        /// Sri Lankan Poya: the day whose evening holds the full moon — the full moon's local
        /// date if it falls after sunset, otherwise the day before.
        /// </summary>
        FullMoonEvening,

        /// <summary>
        /// Vijayadashami: the day Dashami is current in the afternoon (aparahna) — the later day
        /// when it touches both afternoons — or the day after it begins when that day's afternoon
        /// falls under Shravana nakshatra.
        /// </summary>
        Vijayadashami
    }

    /// <summary>
    /// The civil date in <paramref name="year"/> on which tithi <paramref name="tithi"/> of the
    /// regular (nija) month <paramref name="month"/> is observed under <paramref name="rule"/>.
    /// </summary>
    internal static DateTime? FindFestivalDate(int year, HinduMonth month, int tithi, DayRule rule, Place place)
    {
        foreach (var date in FindFestivalDates(year, month, tithi, rule, place))
            return date;

        return null;
    }

    /// <summary>
    /// Every civil date in <paramref name="year"/> on which the tithi falls — a month name can
    /// recur within one Gregorian year (early January and late December).
    /// Intercalary months are included only when <paramref name="adhika"/> is true, and then exclusively.
    /// </summary>
    internal static IEnumerable<DateTime> FindFestivalDates(
        int year, HinduMonth? month, int tithi, DayRule rule, Place place, bool adhika = false)
    {
        foreach (var lunarMonth in MonthsAround(year))
        {
            if (lunarMonth.IsAdhika != adhika || (month is not null && lunarMonth.Month != month))
                continue;

            var date = FindTithiDay(lunarMonth, tithi, rule, place);

            if (date?.Year == year)
                yield return date.Value;
        }
    }

    /// <summary>Every full-moon (Purnima) day in a year, with its lunar month.</summary>
    internal static IEnumerable<(HinduLunarMonth Month, DateTime Date)> FullMoonDays(int year, DayRule rule, Place place)
    {
        foreach (var lunarMonth in MonthsAround(year))
        {
            var date = FindTithiDay(lunarMonth, 15, rule, place);

            if (date?.Year == year)
                yield return (lunarMonth, date.Value);
        }
    }

    internal static DateTime? FindTithiDay(HinduLunarMonth month, int tithi, DayRule rule, Place place)
    {
        var start = TithiBoundary(month, tithi - 1);
        var end = TithiBoundary(month, tithi);
        var firstDay = LocalDate(start, place);
        var lastDay = LocalDate(end, place);

        if (rule == DayRule.TithiStart)
            return firstDay;

        if (rule == DayRule.BhadraFreeEvening)
            return FindBhadraFreeEvening(start, end, firstDay, lastDay, place);

        if (rule == DayRule.FullMoonEvening)
            return FindFullMoonEvening(end, place);

        if (rule == DayRule.Arunodaya)
            return FindArunodaya(start, end, firstDay, lastDay, place);

        if (rule == DayRule.Vijayadashami)
            return FindVijayadashami(start, end, firstDay, lastDay, place);

        DateTime? best = null;
        var bestOverlap = 0.0;
        DateTime? sunriseDay = null;

        for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
        {
            if (!Astro.TrySunriseSunset(day, place.Latitude, place.Longitude, out var sunrise, out var sunset))
                continue;

            // Sunrise is computed for the UT date; shift it onto the local civil day.
            sunrise = AlignToLocalDay(sunrise, day, place);
            sunset = AlignToLocalDay(sunset, day, place);

            if (sunriseDay is null && sunrise >= start && sunrise < end)
                sunriseDay = day;

            var (windowStart, windowEnd) = rule switch
            {
                DayRule.Pradosh => (sunset, sunset + 0.1),
                DayRule.Aparahna => (sunrise + (sunset - sunrise) * 0.6, sunrise + (sunset - sunrise) * 0.8),
                _ => (sunrise, sunrise),
            };

            if (rule == DayRule.Sunrise)
                continue;

            var overlap = Math.Min(windowEnd, end) - Math.Max(windowStart, start);

            if (overlap > bestOverlap + 1e-9)
            {
                bestOverlap = overlap;
                best = day;
            }
        }

        // A tithi that spans no sunrise (kshaya) is kept on the day it begins.
        return best ?? sunriseDay ?? firstDay;
    }

    private static DateTime FindBhadraFreeEvening(double start, double end, DateTime firstDay, DateTime lastDay, Place place)
    {
        // Bhadra (Vishti karana) occupies the first half of the full-moon tithi.
        var usableFrom = (start + end) / 2;
        DateTime? best = null;
        var bestOverlap = 0.0;

        for (var day = firstDay; day <= lastDay; day = day.AddDays(1))
        {
            if (!Astro.TrySunriseSunset(day, place.Latitude, place.Longitude, out _, out var sunset))
                continue;

            sunset = AlignToLocalDay(sunset, day, place);
            var midnight = Astro.ToJulianDay(DateTime.SpecifyKind(day.AddDays(1), DateTimeKind.Utc)) - place.UtcOffsetHours / 24.0;
            var overlap = Math.Min(midnight, end) - Math.Max(sunset, usableFrom);

            if (overlap > bestOverlap + 1e-9)
            {
                bestOverlap = overlap;
                best = day;
            }
        }

        return best ?? lastDay;
    }

    private static DateTime FindFullMoonEvening(double fullMoon, Place place)
    {
        var day = LocalDate(fullMoon, place);

        if (Astro.TrySunriseSunset(day, place.Latitude, place.Longitude, out _, out var sunset) &&
            fullMoon < AlignToLocalDay(sunset, day, place))
            return day.AddDays(-1);

        return day;
    }

    private static DateTime FindArunodaya(double start, double end, DateTime firstDay, DateTime lastDay, Place place)
    {
        const double arunodayaDays = 96.0 / 1440.0;

        for (var day = firstDay; day <= lastDay.AddDays(1); day = day.AddDays(1))
        {
            if (!Astro.TrySunriseSunset(day, place.Latitude, place.Longitude, out var sunrise, out _))
                continue;

            var dawn = AlignToLocalDay(sunrise, day, place) - arunodayaDays;

            if (dawn >= start && dawn < end)
                return day;
        }

        // The tithi spans no dawn: keep it on the day it ends.
        return lastDay;
    }

    private static DateTime FindVijayadashami(double start, double end, DateTime firstDay, DateTime lastDay, Place place)
    {
        double Overlap(DateTime day, out double afternoonMid)
        {
            afternoonMid = 0;

            if (!Astro.TrySunriseSunset(day, place.Latitude, place.Longitude, out var sunrise, out var sunset))
                return 0;

            sunrise = AlignToLocalDay(sunrise, day, place);
            sunset = AlignToLocalDay(sunset, day, place);
            var from = sunrise + (sunset - sunrise) * 0.6;
            var to = sunrise + (sunset - sunrise) * 0.8;
            afternoonMid = (from + to) / 2;
            return Math.Max(0, Math.Min(to, end) - Math.Max(from, start));
        }

        var day1 = firstDay;
        var day2 = firstDay.AddDays(1);
        var onDay1 = Overlap(day1, out _) > 0;
        var onDay2 = day2 <= lastDay && Overlap(day2, out var mid2) > 0;

        // Shravana nakshatra spans 280°–293°20′ of sidereal lunar longitude.
        var shravanaOnDay2 = false;

        if (day2 <= lastDay && Astro.TrySunriseSunset(day2, place.Latitude, place.Longitude, out var sunrise2, out var sunset2))
        {
            sunrise2 = AlignToLocalDay(sunrise2, day2, place);
            sunset2 = AlignToLocalDay(sunset2, day2, place);
            var afternoon = sunrise2 + (sunset2 - sunrise2) * 0.7;
            var moon = Astro.SiderealMoonLongitude(afternoon);
            shravanaOnDay2 = moon >= 280 && moon < 280 + 40.0 / 3 && sunrise2 >= start && sunrise2 < end;
        }

        if (onDay2 || shravanaOnDay2)
            return day2;

        if (onDay1)
            return day1;

        return firstDay;
    }

    /// <summary>The instant elongation reaches 12° × <paramref name="index"/> within the month.</summary>
    private static double TithiBoundary(HinduLunarMonth month, int index)
    {
        if (index <= 0)
            return month.StartJd;

        if (index >= 30)
            return month.EndJd;

        var target = index * TithiDegrees;
        return Astro.FindElongation(target, month.StartJd + target / MeanElongationRate);
    }

    private static DateTime LocalDate(double jdUt, Place place)
        => Astro.FromJulianDay(jdUt + place.UtcOffsetHours / 24.0).Date;

    private static double AlignToLocalDay(double jdUt, DateTime localDay, Place place)
    {
        var local = LocalDate(jdUt, place);
        return jdUt + (localDay - local).TotalDays;
    }
}
