namespace Multiverse.Globalization.Countries;

/// <summary>
/// Islamic (Hijri) and East Asian lunisolar holidays.
/// <para>
/// Islamic dates come from the Umm al-Qura calendar and are flagged
/// <see cref="MovableHoliday.IsEstimated"/>: the official date follows the sighting of the new
/// moon and is often a day later in countries that sight locally. Where a country's holiday
/// length is set each year by decree, only the days fixed in law or consistently granted are
/// listed. Hindu and Buddhist holidays computed from <see cref="HinduCalendar"/> are in
/// <c>MovableHolidayHelper.Indic.cs</c>; Thai, Burmese and Mongolian calendars are not modelled.
/// </para>
/// </summary>
public static partial class MovableHolidayHelper
{
    // Hijri months.
    private const int Muharram = 1;
    private const int RabiAlAwwal = 3;
    private const int Rajab = 7;
    private const int Shaban = 8;
    private const int Ramadan = 9;
    private const int Shawwal = 10;
    private const int DhuAlHijjah = 12;

    private static void AddLunarHolidays(Dictionary<string, List<MovableHoliday>> d)
    {
        // ══════════════════════════════════════════════════════════════
        //  Islamic holidays
        // ══════════════════════════════════════════════════════════════

        // ── Middle East & North Africa ──
        // Saudi labour law grants four days from the day after Ramadan 29: Ramadan 30 plus
        // Shawwal 1–3 in a 30-day Ramadan, Shawwal 1–4 in a 29-day one.
        Add(d, "SA", [.. EidAlFitr(3), .. SaudiEidAlFitrExtraDays(), DayOfArafah(), .. EidAlAdha(3)]);

        // The UAE private-sector holiday has run from Ramadan 29 through Shawwal 3 since 2024
        // (Ramadan 30 as well when the month has 30 days). Earlier years were set by yearly decree.
        Add(d, "AE", [.. EidAlFitr(3), .. PreEidAlFitrDays(fromYear: 2024), DayOfArafah(), .. EidAlAdha(3),
            IslamicNewYear(), Mawlid()]);
        Add(d, "QA", [.. EidAlFitr(3), .. EidAlAdha(3)]);
        Add(d, "KW", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(3), IslamicNewYear(), IsraMiraj(), Mawlid()]);
        Add(d, "BH", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(3), IslamicNewYear(), .. Ashura(2), Mawlid()]);
        Add(d, "OM", [.. EidAlFitr(3), .. EidAlAdha(3), IslamicNewYear(), IsraMiraj(), Mawlid()]);
        Add(d, "JO", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(3), IslamicNewYear(), Mawlid()]);
        Add(d, "IQ", [.. EidAlFitr(3), .. EidAlAdha(3), IslamicNewYear(), .. Ashura(1), Mawlid()]);
        Add(d, "EG", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(3), IslamicNewYear(), Mawlid()]);
        Add(d, "MA", [.. EidAlFitr(2), .. EidAlAdha(2), IslamicNewYear(), Mawlid(), Hijri("Mawlid an-Nabi (Day 2)", RabiAlAwwal, 13)]);
        Add(d, "DZ", [.. EidAlFitr(2), .. EidAlAdha(2), IslamicNewYear(), .. Ashura(1), Mawlid()]);
        Add(d, "TN", [.. EidAlFitr(2), .. EidAlAdha(2), IslamicNewYear(), Mawlid()]);
        Add(d, "TR", [.. EidAlFitr(3), .. EidAlAdha(4)]);

        foreach (var code in new[] { "YE", "SY", "LY", "SD", "MR", "SO", "DJ", "KM", "LB", "PS" })
            Add(d, code, [.. EidAlFitr(1), .. EidAlAdha(1)]);

        // ── South & Central Asia ──
        Add(d, "PK", [.. EidAlFitr(3), .. EidAlAdha(3), Hijri("Ashura (9th Muharram)", Muharram, 9),
            Hijri("Ashura (10th Muharram)", Muharram, 10), Mawlid()]);
        Add(d, "BD", [.. EidAlFitr(3), .. EidAlAdha(3), .. Ashura(1), Mawlid(),
            Hijri("Shab-e-Barat", Shaban, 15), Hijri("Shab-e-Qadr", Ramadan, 27)]);
        Add(d, "AF", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(3), Mawlid()]);
        Add(d, "IN", [.. EidAlFitr(1), .. EidAlAdha(1), .. Ashura(1), Mawlid()]);
        Add(d, "LK", [.. EidAlFitr(1), .. EidAlAdha(1), Mawlid()]);
        Add(d, "MV", [.. EidAlFitr(3), DayOfArafah(), .. EidAlAdha(4), IslamicNewYear(), Mawlid()]);
        Add(d, "AZ", [.. EidAlFitr(2), .. EidAlAdha(2)]);
        Add(d, "KZ", [.. EidAlAdha(1)]);

        foreach (var code in new[] { "UZ", "KG", "TJ", "TM" })
            Add(d, code, [.. EidAlFitr(1), .. EidAlAdha(1)]);

        // ── Southeast Asia ──
        Add(d, "ID", [.. EidAlFitr(2), .. EidAlAdha(1), IslamicNewYear(), IsraMiraj(), Mawlid()]);
        Add(d, "MY", [.. EidAlFitr(2), .. EidAlAdha(1), IslamicNewYear(), Mawlid()]);
        Add(d, "BN", [.. EidAlFitr(3), .. EidAlAdha(1), IslamicNewYear(), IsraMiraj(), Mawlid(),
            Hijri("First Day of Ramadan", Ramadan, 1), Hijri("Nuzul Al-Quran", Ramadan, 17)]);
        Add(d, "SG", [.. EidAlFitr(1), .. EidAlAdha(1)]);
        Add(d, "PH", [.. EidAlFitr(1), .. EidAlAdha(1)]);

        // ── Sub-Saharan Africa ──
        Add(d, "NG", [.. EidAlFitr(2), .. EidAlAdha(2), Mawlid()]);
        Add(d, "SN", [.. EidAlFitr(1), .. EidAlAdha(1), .. Ashura(1), Mawlid()]);
        Add(d, "ET", [.. EidAlFitr(1), .. EidAlAdha(1), Mawlid()]);
        Add(d, "TZ", [.. EidAlFitr(1), .. EidAlAdha(1), Mawlid()]);

        foreach (var code in new[] { "KE", "UG", "GH", "ER", "ML", "NE", "TD", "BF", "GM", "GN", "SL", "CI", "CM", "BJ", "TG" })
            Add(d, code, [.. EidAlFitr(1), .. EidAlAdha(1)]);

        // ── Europe & the Americas ──
        Add(d, "AL", [.. EidAlFitr(1), .. EidAlAdha(1)]);
        Add(d, "MK", [.. EidAlFitr(1)]);
        Add(d, "TT", [.. EidAlFitr(1)]);
        Add(d, "GY", [.. EidAlAdha(1), Mawlid()]);
        Add(d, "MU", [.. EidAlFitr(1)]);
        Add(d, "FJ", [Mawlid()]);

        // ══════════════════════════════════════════════════════════════
        //  East Asian lunisolar holidays
        // ══════════════════════════════════════════════════════════════

        // China: four statutory Spring Festival days (Eve + days 1–3) since 2025; three before.
        // Make-up working weekends (调休) announced annually by the State Council are not modelled.
        Add(d, "CN",
        [
            new("Spring Festival Eve", HolidayType.Public,
                year => year >= 2025 ? MovableHoliday.FromChineseLunar(year, 1, 1, -1) : null),
            Chinese("Spring Festival", 1, 1, HolidayType.Public),
            Chinese("Spring Festival (Day 2)", 1, 2, HolidayType.Public),
            Chinese("Spring Festival (Day 3)", 1, 3, HolidayType.Public),
            new("Qingming Festival", HolidayType.Public, MovableHoliday.ComputeQingming),
            Chinese("Dragon Boat Festival", 5, 5, HolidayType.Public),
            Chinese("Mid-Autumn Festival", 8, 15, HolidayType.Public),
        ]);

        Add(d, "TW",
        [
            Chinese("Lunar New Year's Eve", 1, 1, HolidayType.Public, offsetDays: -1),
            Chinese("Lunar New Year", 1, 1, HolidayType.Public),
            Chinese("Lunar New Year (Day 2)", 1, 2, HolidayType.Public),
            Chinese("Lunar New Year (Day 3)", 1, 3, HolidayType.Public),
            Chinese("Dragon Boat Festival", 5, 5, HolidayType.Public),
            Chinese("Mid-Autumn Festival", 8, 15, HolidayType.Public),
        ]);

        foreach (var code in new[] { "HK", "MO" })
        {
            Add(d, code,
            [
                Chinese("Lunar New Year", 1, 1, HolidayType.Public),
                Chinese("Lunar New Year (Day 2)", 1, 2, HolidayType.Public),
                Chinese("Lunar New Year (Day 3)", 1, 3, HolidayType.Public),
                new("Ching Ming Festival", HolidayType.Public, MovableHoliday.ComputeQingming),
                Chinese("Buddha's Birthday", 4, 8, HolidayType.Religious),
                Chinese("Tuen Ng Festival", 5, 5, HolidayType.Public),
                Chinese("Day following Mid-Autumn Festival", 8, 16, HolidayType.Public),
                Chinese("Chung Yeung Festival", 9, 9, HolidayType.Public),
            ]);
        }

        Add(d, "KR",
        [
            Korean("Seollal Eve", 1, 1, HolidayType.Public, offsetDays: -1),
            Korean("Seollal", 1, 1, HolidayType.Public),
            Korean("Seollal (Day 2)", 1, 2, HolidayType.Public),
            Korean("Buddha's Birthday", 4, 8, HolidayType.National),
            Korean("Chuseok Eve", 8, 14, HolidayType.Public),
            Korean("Chuseok", 8, 15, HolidayType.Public),
            Korean("Chuseok (Day 2)", 8, 16, HolidayType.Public),
        ]);

        // Vietnam reckons its calendar on UTC+7, so Tết occasionally falls a day before
        // Chinese New Year (most recently 2007). Flagged as estimated for that reason.
        Add(d, "VN",
        [
            Chinese("Tết Eve", 1, 1, HolidayType.Public, offsetDays: -1, isEstimated: true),
            Chinese("Tết", 1, 1, HolidayType.Public, isEstimated: true),
            Chinese("Tết (Day 2)", 1, 2, HolidayType.Public, isEstimated: true),
            Chinese("Tết (Day 3)", 1, 3, HolidayType.Public, isEstimated: true),
            Chinese("Hùng Kings' Commemoration", 3, 10, HolidayType.National, isEstimated: true),
        ]);

        Add(d, "SG", [Chinese("Chinese New Year", 1, 1, HolidayType.Public), Chinese("Chinese New Year (Day 2)", 1, 2, HolidayType.Public)]);
        Add(d, "MY", [Chinese("Chinese New Year", 1, 1, HolidayType.Public), Chinese("Chinese New Year (Day 2)", 1, 2, HolidayType.Public)]);
        Add(d, "BN", [Chinese("Chinese New Year", 1, 1, HolidayType.Public)]);
        Add(d, "ID", [Chinese("Chinese New Year", 1, 1, HolidayType.Public)]);
        Add(d, "PH", [Chinese("Chinese New Year", 1, 1, HolidayType.Public)]);
    }

    // ── Builders ────────────────────────────────────────────────────

    private static void Add(Dictionary<string, List<MovableHoliday>> d, string code, List<MovableHoliday> holidays)
    {
        if (!d.TryGetValue(code, out var list))
        {
            list = [];
            d[code] = list;
        }

        list.AddRange(holidays);
    }

    private static MovableHoliday Hijri(string name, int month, int day, HolidayType type = HolidayType.Religious)
        => new(name, type, year => MovableHoliday.FromHijri(year, month, day), isEstimated: true);

    private static IEnumerable<MovableHoliday> Days(string name, int month, int firstDay, int count)
    {
        for (var i = 0; i < count; i++)
            yield return Hijri(i == 0 ? name : $"{name} (Day {i + 1})", month, firstDay + i);
    }

    private static IEnumerable<MovableHoliday> EidAlFitr(int days) => Days("Eid al-Fitr", Shawwal, 1, days);

    /// <summary>Ramadan 29 and 30 as days off, from <paramref name="fromYear"/>; Ramadan 30 exists only in a 30-day month.</summary>
    private static IEnumerable<MovableHoliday> PreEidAlFitrDays(int fromYear)
    {
        foreach (var day in new[] { 29, 30 })
            yield return new MovableHoliday($"Eid al-Fitr Holiday (Ramadan {day})", HolidayType.Religious,
                year => year >= fromYear ? MovableHoliday.FromHijri(year, Ramadan, day) : [],
                isEstimated: true);
    }

    /// <summary>
    /// The days of Saudi Arabia's four-day Eid al-Fitr leave not already covered by Shawwal 1–3:
    /// Ramadan 30 when the month has 30 days, otherwise Shawwal 4.
    /// </summary>
    private static IEnumerable<MovableHoliday> SaudiEidAlFitrExtraDays()
    {
        yield return new MovableHoliday("Eid al-Fitr Holiday (Ramadan 30)", HolidayType.Religious,
            year => MovableHoliday.FromHijri(year, Ramadan, 30), isEstimated: true);

        yield return new MovableHoliday("Eid al-Fitr (Day 4)", HolidayType.Religious, year =>
        {
            var dates = new List<DateTime>(1);

            foreach (var fourthDay in MovableHoliday.FromHijri(year, Shawwal, 4))
            {
                // Shawwal 4 is leave only when it is the fourth day counted from Ramadan 29,
                // that is, when the day before Shawwal 1 is Ramadan 29 rather than Ramadan 30.
                var lastDayOfRamadan = fourthDay.AddDays(-4);

                if (!MovableHoliday.FromHijri(lastDayOfRamadan.Year, Ramadan, 30).Contains(lastDayOfRamadan))
                    dates.Add(fourthDay);
            }

            return dates;
        }, isEstimated: true);
    }

    private static IEnumerable<MovableHoliday> EidAlAdha(int days) => Days("Eid al-Adha", DhuAlHijjah, 10, days);

    private static MovableHoliday DayOfArafah() => Hijri("Day of Arafah", DhuAlHijjah, 9);

    private static MovableHoliday IslamicNewYear() => Hijri("Islamic New Year", Muharram, 1);

    private static MovableHoliday Mawlid() => Hijri("Mawlid an-Nabi", RabiAlAwwal, 12);

    private static MovableHoliday IsraMiraj() => Hijri("Isra and Mi'raj", Rajab, 27);

    /// <summary>Ashura on 10 Muharram, or Tasu'a and Ashura (9–10 Muharram) when two days.</summary>
    private static IEnumerable<MovableHoliday> Ashura(int days)
    {
        if (days == 2)
            yield return Hijri("Tasu'a", Muharram, 9);

        yield return Hijri("Ashura", Muharram, 10);
    }

    private static MovableHoliday Chinese(
        string name, int month, int day, HolidayType type, int offsetDays = 0, bool isEstimated = false)
        => new(name, type, year => Single(MovableHoliday.FromChineseLunar(year, month, day, offsetDays)), isEstimated);

    private static MovableHoliday Korean(string name, int month, int day, HolidayType type, int offsetDays = 0)
        => new(name, type, year => Single(MovableHoliday.FromKoreanLunar(year, month, day, offsetDays)), isEstimated: false);

    private static IReadOnlyList<DateTime> Single(DateTime? date) => date.HasValue ? [date.Value] : [];
}
