namespace Multiverse.Globalization.Astronomy;

/// <summary>
/// Moon phase instants computed from the positions of the Sun and Moon — accurate to within a
/// few minutes for 1900–2100. All times are UTC.
/// </summary>
public static class LunarPhases
{
    /// <summary>The first new moon at or after <paramref name="fromUtc"/>.</summary>
    public static DateTime NextNewMoon(DateTime fromUtc)
        => Astro.FromJulianDay(Astro.NextNewMoon(Astro.ToJulianDay(ToUtc(fromUtc))));

    /// <summary>The first full moon at or after <paramref name="fromUtc"/>.</summary>
    public static DateTime NextFullMoon(DateTime fromUtc)
        => Astro.FromJulianDay(Astro.NextFullMoon(Astro.ToJulianDay(ToUtc(fromUtc))));

    /// <summary>
    /// The Moon's elongation from the Sun in degrees at an instant: 0 at new moon, 90 at first
    /// quarter, 180 at full moon, 270 at last quarter.
    /// </summary>
    public static double GetElongation(DateTime utc) => Astro.Elongation(Astro.ToJulianDay(ToUtc(utc)));

    internal static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
