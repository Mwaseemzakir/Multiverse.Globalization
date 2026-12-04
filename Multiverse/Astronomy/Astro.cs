namespace Multiverse.Globalization.Astronomy;

/// <summary>
/// Low-level solar and lunar positions after Jean Meeus, <i>Astronomical Algorithms</i>
/// (2nd ed.): the Sun from chapter 25 (≈0.01°), the Moon from chapter 47 with the main
/// periodic terms (≈0.003°), sunrise and sunset after the NOAA solar calculator (≈1 min).
/// Accurate enough to place a lunar day (tithi, 12° of elongation) to within a few minutes.
/// All instants are Julian Days in Universal Time unless noted.
/// </summary>
internal static class Astro
{
    private const double Deg = Math.PI / 180.0;

    /// <summary>Julian Day of 0001-01-01T00:00 UTC, the origin of <see cref="DateTime.Ticks"/>.</summary>
    private const double JulianDayOfDateTimeEpoch = 1721425.5;

    /// <summary>Mean length of a synodic month in days.</summary>
    internal const double SynodicMonth = 29.530588861;

    internal static double ToJulianDay(DateTime utc)
        => JulianDayOfDateTimeEpoch + utc.Ticks / (double)TimeSpan.TicksPerDay;

    internal static DateTime FromJulianDay(double jd)
        => new(checked((long)Math.Round((jd - JulianDayOfDateTimeEpoch) * TimeSpan.TicksPerDay)), DateTimeKind.Utc);

    /// <summary>
    /// ΔT = TT − UT in seconds (Espenak &amp; Meeus polynomials). Errors of a few seconds are
    /// irrelevant at the precision used here.
    /// </summary>
    internal static double DeltaTSeconds(double year)
    {
        if (year >= 1961 && year < 1986)
        {
            var t = year - 1975;
            return 45.45 + 1.067 * t - t * t / 260 - t * t * t / 718;
        }

        if (year >= 1986 && year < 2005)
        {
            var t = year - 2000;
            return 63.86 + 0.3345 * t - 0.060374 * t * t + 0.0017275 * t * t * t
                   + 0.000651814 * Math.Pow(t, 4) + 0.00002373599 * Math.Pow(t, 5);
        }

        if (year >= 2005 && year < 2050)
        {
            var t = year - 2000;
            return 62.92 + 0.32217 * t + 0.005589 * t * t;
        }

        var u = (year - 1820) / 100;

        if (year >= 2050 && year < 2150)
            return -20 + 32 * u * u - 0.5628 * (2150 - year);

        return -20 + 32 * u * u;
    }

    /// <summary>Julian centuries of Terrestrial Time since J2000.0 for a UT Julian Day.</summary>
    private static double CenturiesTT(double jdUt)
    {
        var year = 2000 + (jdUt - 2451545.0) / 365.25;
        var jde = jdUt + DeltaTSeconds(year) / 86400.0;
        return (jde - 2451545.0) / 36525.0;
    }

    internal static double Normalize(double degrees)
    {
        var d = degrees % 360.0;
        return d < 0 ? d + 360.0 : d;
    }

    // ── Sun ─────────────────────────────────────────────────────────

    /// <summary>The Sun's apparent tropical longitude in degrees (Meeus 25, low accuracy).</summary>
    internal static double SunLongitude(double jdUt)
    {
        var t = CenturiesTT(jdUt);
        var l0 = 280.46646 + 36000.76983 * t + 0.0003032 * t * t;
        var m = (357.52911 + 35999.05029 * t - 0.0001537 * t * t) * Deg;
        var c = (1.914602 - 0.004817 * t - 0.000014 * t * t) * Math.Sin(m)
                + (0.019993 - 0.000101 * t) * Math.Sin(2 * m)
                + 0.000289 * Math.Sin(3 * m);
        var omega = (125.04 - 1934.136 * t) * Deg;
        return Normalize(l0 + c - 0.00569 - 0.00478 * Math.Sin(omega));
    }

    /// <summary>
    /// Lahiri (Chitrapaksha) ayanamsa in degrees — the offset between the tropical and the
    /// sidereal zodiac used by the Indian national calendar.
    /// </summary>
    internal static double LahiriAyanamsa(double jdUt)
        => 23.85306 + (jdUt - 2451545.0) / 36525.0 * 1.396971;

    /// <summary>The Sun's sidereal (nirayana) longitude in degrees.</summary>
    internal static double SiderealSunLongitude(double jdUt)
        => Normalize(SunLongitude(jdUt) - LahiriAyanamsa(jdUt));

    // ── Moon ────────────────────────────────────────────────────────

    // Meeus table 47.A, longitude terms: multiples of D, M, M', F and the coefficient in 1e-6°.
    private static readonly (int D, int M, int Mp, int F, int Coefficient)[] MoonLongitudeTerms =
    [
        (0, 0, 1, 0, 6288774), (2, 0, -1, 0, 1274027), (2, 0, 0, 0, 658314), (0, 0, 2, 0, 213618),
        (0, 1, 0, 0, -185116), (0, 0, 0, 2, -114332), (2, 0, -2, 0, 58793), (2, -1, -1, 0, 57066),
        (2, 0, 1, 0, 53322), (2, -1, 0, 0, 45758), (0, 1, -1, 0, -40923), (1, 0, 0, 0, -34720),
        (0, 1, 1, 0, -30383), (2, 0, 0, -2, 15327), (0, 0, 1, 2, -12528), (0, 0, 1, -2, 10980),
        (4, 0, -1, 0, 10675), (0, 0, 3, 0, 10034), (4, 0, -2, 0, 8548), (2, 1, -1, 0, -7888),
        (2, 1, 0, 0, -6766), (1, 0, -1, 0, -5163), (1, 1, 0, 0, 4987), (2, -1, 1, 0, 4036),
        (2, 0, 2, 0, 3994), (4, 0, 0, 0, 3861), (2, 0, -3, 0, 3665), (0, 1, -2, 0, -2689),
        (2, 0, -1, 2, -2602), (2, -1, -2, 0, 2390), (1, 0, 1, 0, -2348), (2, -2, 0, 0, 2236),
        (0, 1, 2, 0, -2120), (0, 2, 0, 0, -2069), (2, -2, -1, 0, 2048), (2, 0, 1, -2, -1773),
        (2, 0, 0, 2, -1595), (4, -1, -1, 0, 1215), (0, 0, 2, 2, -1110), (3, 0, -1, 0, -892),
        (2, 1, 1, 0, -810), (4, -1, -2, 0, 759), (0, 2, -1, 0, -713), (2, 2, -1, 0, -700),
        (2, 1, -2, 0, 691), (2, -1, 0, -2, 596), (4, 0, 1, 0, 549), (0, 0, 4, 0, 537),
        (4, -1, 0, 0, 520), (1, 0, -2, 0, -487), (2, 1, 0, -2, -399), (0, 0, 2, -2, -381),
        (1, 1, 1, 0, 351), (3, 0, -2, 0, -340), (4, 0, -3, 0, 330), (2, -1, 2, 0, 327),
        (0, 2, 1, 0, -323), (1, 1, -1, 0, 299), (2, 0, 3, 0, 294),
    ];

    /// <summary>The Moon's geocentric longitude in degrees, before nutation (Meeus 47).</summary>
    internal static double MoonLongitude(double jdUt)
    {
        var t = CenturiesTT(jdUt);
        var t2 = t * t;
        var t3 = t2 * t;
        var t4 = t3 * t;

        var lp = 218.3164477 + 481267.88123421 * t - 0.0015786 * t2 + t3 / 538841 - t4 / 65194000;
        var d = (297.8501921 + 445267.1114034 * t - 0.0018819 * t2 + t3 / 545868 - t4 / 113065000) * Deg;
        var m = (357.5291092 + 35999.0502909 * t - 0.0001536 * t2 + t3 / 24490000) * Deg;
        var mp = (134.9633964 + 477198.8675055 * t + 0.0087414 * t2 + t3 / 69699 - t4 / 14712000) * Deg;
        var f = (93.2720950 + 483202.0175233 * t - 0.0036539 * t2 - t3 / 3526000 + t4 / 863310000) * Deg;
        var a1 = (119.75 + 131.849 * t) * Deg;
        var a2 = (53.09 + 479264.290 * t) * Deg;
        var e = 1 - 0.002516 * t - 0.0000074 * t2;

        var sum = 0.0;

        foreach (var (dm, mm, mpm, fm, coefficient) in MoonLongitudeTerms)
        {
            var term = coefficient * Math.Sin(dm * d + mm * m + mpm * mp + fm * f);

            if (mm == 1 || mm == -1)
                term *= e;
            else if (mm == 2 || mm == -2)
                term *= e * e;

            sum += term;
        }

        sum += 3958 * Math.Sin(a1) + 1962 * Math.Sin(lp * Deg - f) + 318 * Math.Sin(a2);

        // Nutation in longitude is omitted: it shifts Sun and Moon alike and cancels in the
        // elongation, which is all the calendar needs.
        return Normalize(lp + sum / 1_000_000.0);
    }

    /// <summary>The Moon's sidereal (nirayana) longitude in degrees — used for nakshatras.</summary>
    internal static double SiderealMoonLongitude(double jdUt)
        => Normalize(MoonLongitude(jdUt) - LahiriAyanamsa(jdUt));

    /// <summary>Elongation of the Moon from the Sun, 0–360°: 0 at new moon, 180 at full moon.</summary>
    internal static double Elongation(double jdUt) => Normalize(MoonLongitude(jdUt) - SunLongitude(jdUt));

    /// <summary>
    /// The instant nearest <paramref name="guessJd"/> at which the elongation equals
    /// <paramref name="targetDegrees"/>, by Newton iteration on the mean synodic rate.
    /// </summary>
    internal static double FindElongation(double targetDegrees, double guessJd)
    {
        const double meanRate = 360.0 / SynodicMonth;
        var jd = guessJd;

        for (var i = 0; i < 50; i++)
        {
            var diff = Normalize(targetDegrees - Elongation(jd) + 180.0) - 180.0;
            jd += diff / meanRate;

            if (Math.Abs(diff) < 1e-6)
                break;
        }

        return jd;
    }

    /// <summary>The first new moon at or after <paramref name="jdUt"/>.</summary>
    internal static double NextNewMoon(double jdUt) => NextPhase(jdUt, 0.0);

    /// <summary>The first full moon at or after <paramref name="jdUt"/>.</summary>
    internal static double NextFullMoon(double jdUt) => NextPhase(jdUt, 180.0);

    private static double NextPhase(double jdUt, double targetDegrees)
    {
        const double meanRate = 360.0 / SynodicMonth;
        var ahead = Normalize(targetDegrees - Elongation(jdUt));
        var found = FindElongation(targetDegrees, jdUt + ahead / meanRate);

        // Guard against converging onto the previous phase.
        return found < jdUt - 1e-6 ? FindElongation(targetDegrees, found + SynodicMonth) : found;
    }

    // ── Sunrise / sunset ────────────────────────────────────────────

    /// <summary>
    /// Sunrise and sunset for a civil date at a location, as UT Julian Days (NOAA algorithm,
    /// standard refraction, upper limb). Returns false during polar day or night.
    /// </summary>
    internal static bool TrySunriseSunset(DateTime date, double latitude, double longitude, out double sunrise, out double sunset)
    {
        sunrise = sunset = 0;
        var midnight = ToJulianDay(new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc));

        // Evaluate the Sun at local solar noon, then refine once from the result.
        var noon = midnight + 0.5 - longitude / 360.0;
        double eqTime = 0, declination = 0;

        for (var i = 0; i < 2; i++)
        {
            SolarPosition(noon, out declination, out eqTime);
            noon = midnight + (720 - 4 * longitude - eqTime) / 1440.0;
        }

        var cosHourAngle = (Math.Cos(90.833 * Deg) / (Math.Cos(latitude * Deg) * Math.Cos(declination * Deg)))
                           - Math.Tan(latitude * Deg) * Math.Tan(declination * Deg);

        if (cosHourAngle < -1 || cosHourAngle > 1)
            return false;

        var hourAngleDays = Math.Acos(cosHourAngle) / Deg * 4 / 1440.0;
        sunrise = noon - hourAngleDays;
        sunset = noon + hourAngleDays;
        return true;
    }

    /// <summary>Solar declination (°) and the equation of time (minutes), NOAA formulation.</summary>
    private static void SolarPosition(double jdUt, out double declination, out double equationOfTimeMinutes)
    {
        var t = (jdUt - 2451545.0) / 36525.0;
        var l0 = Normalize(280.46646 + t * (36000.76983 + t * 0.0003032));
        var m = 357.52911 + t * (35999.05029 - 0.0001537 * t);
        var e = 0.016708634 - t * (0.000042037 + 0.0000001267 * t);
        var c = Math.Sin(m * Deg) * (1.914602 - t * (0.004817 + 0.000014 * t))
                + Math.Sin(2 * m * Deg) * (0.019993 - 0.000101 * t)
                + Math.Sin(3 * m * Deg) * 0.000289;
        var omega = 125.04 - 1934.136 * t;
        var lambda = l0 + c - 0.00569 - 0.00478 * Math.Sin(omega * Deg);
        var epsilon0 = 23 + (26 + (21.448 - t * (46.815 + t * (0.00059 - t * 0.001813))) / 60) / 60;
        var epsilon = epsilon0 + 0.00256 * Math.Cos(omega * Deg);

        declination = Math.Asin(Math.Sin(epsilon * Deg) * Math.Sin(lambda * Deg)) / Deg;

        var y = Math.Pow(Math.Tan(epsilon * Deg / 2), 2);
        var eq = y * Math.Sin(2 * l0 * Deg) - 2 * e * Math.Sin(m * Deg)
                 + 4 * e * y * Math.Sin(m * Deg) * Math.Cos(2 * l0 * Deg)
                 - 0.5 * y * y * Math.Sin(4 * l0 * Deg) - 1.25 * e * e * Math.Sin(2 * m * Deg);
        equationOfTimeMinutes = 4 * eq / Deg;
    }
}
