using static Multiverse.Globalization.Holidays.HinduCalendar;

namespace Multiverse.Globalization.Countries;

/// <summary>
/// Hindu and Buddhist holidays computed from the astronomical <see cref="HinduCalendar"/>.
/// <para>
/// Each rule reproduces the traditional observance: Diwali where the new-moon tithi holds at
/// dusk, Holi the morning after the Holika bonfire, Vijayadashami in the afternoon, Buddha Purnima
/// at sunrise, the Tamil Deepavali at dawn, Sri Lankan Poya by the evening of the full moon.
/// Checked against published holiday lists for 2015–2027 — Indian festivals and Singapore's
/// Vesak and Deepavali, and Sri Lanka's Poya days for 2023–2027. Published dates that the rule
/// misses are pinned, so those years are exact; all rules are flagged
/// <see cref="MovableHoliday.IsEstimated"/> because later years remain predictions.
/// </para>
/// </summary>
public static partial class MovableHolidayHelper
{
    private static void AddIndicHolidays(Dictionary<string, List<MovableHoliday>> d)
    {
        // ── India (Central Government gazetted holidays) ──
        Add(d, "IN",
        [
            Indic("Holi", HolidayType.Religious,
                // The festival of colours is the morning after the Holika Dahan bonfire.
                year => FindFestivalDate(year, HinduMonth.Phalguna, 15, DayRule.BhadraFreeEvening, Place.NewDelhi)?.AddDays(1),
                Pin(2022, 3, 18), Pin(2027, 3, 22)),
            Indic("Buddha Purnima", HolidayType.Religious,
                year => FindFestivalDate(year, HinduMonth.Vaishakha, 15, DayRule.Sunrise, Place.NewDelhi)),
            Indic("Dussehra", HolidayType.Religious,
                year => FindFestivalDate(year, HinduMonth.Ashvin, 10, DayRule.Vijayadashami, Place.NewDelhi),
                Pin(2026, 10, 20)),
            Indic("Diwali", HolidayType.Religious,
                year => FindFestivalDate(year, HinduMonth.Ashvin, 30, DayRule.Pradosh, Place.NewDelhi)),
        ]);

        // ── Tamil Deepavali (Naraka Chaturdashi at dawn) ──
        foreach (var code in new[] { "SG", "MY" })
            Add(d, code, [TamilDeepavali(Place.Chennai)]);

        Add(d, "LK", [TamilDeepavali(Place.Colombo)]);

        // ── Singapore Vesak: the 15th day of the fourth Chinese lunar month ──
        Add(d, "SG",
        [
            new("Vesak Day", HolidayType.Religious,
                year => MovableHoliday.FromChineseLunar(year, 4, 15) is { } date ? [date] : [], isEstimated: true),
        ]);

        // ── Sri Lanka: every full moon is a Poya holiday ──
        AddSriLankaPoyaDays(d);
    }

    private static MovableHoliday TamilDeepavali(Place place)
        => Indic("Deepavali", HolidayType.Religious,
            year => FindFestivalDate(year, HinduMonth.Ashvin, 29, DayRule.Arunodaya, place));

    // ── Sri Lankan Poya ─────────────────────────────────────────────

    private static void AddSriLankaPoyaDays(Dictionary<string, List<MovableHoliday>> d)
    {
        // Built here rather than as static fields: partial-class static initialisers run in an
        // unspecified order, and this runs during MovableHolidayHelper's own initialisation.

        // Sinhala names of the full moons, by the Hindu lunar month they close.
        var poyaNames = new Dictionary<HinduMonth, string>
        {
            [HinduMonth.Chaitra] = "Bak",
            [HinduMonth.Vaishakha] = "Vesak",
            [HinduMonth.Jyeshtha] = "Poson",
            [HinduMonth.Ashadha] = "Esala",
            [HinduMonth.Shravana] = "Nikini",
            [HinduMonth.Bhadrapada] = "Binara",
            [HinduMonth.Ashvin] = "Vap",
            [HinduMonth.Kartika] = "Il",
            [HinduMonth.Margashirsha] = "Unduvap",
            [HinduMonth.Pausha] = "Duruthu",
            [HinduMonth.Magha] = "Navam",
            [HinduMonth.Phalguna] = "Medin",
        };

        // Published Poya dates the astronomical rule does not reproduce — the Sinhala almanac is
        // reckoned traditionally and can differ by a day — and the years Sri Lanka placed its
        // extra (Adhi) Poya differently from the Indian intercalary month.
        var poyaPins = new Dictionary<HinduMonth, (int Year, int Month, int Day)[]>
        {
            [HinduMonth.Ashadha] = [(2023, 7, 3)],
            [HinduMonth.Shravana] = [(2023, 8, 1)],
            [HinduMonth.Bhadrapada] = [(2023, 9, 29)],
            [HinduMonth.Ashvin] = [(2024, 10, 17)],
            [HinduMonth.Pausha] = [(2026, 1, 3), (2027, 1, 22)],
            [HinduMonth.Phalguna] = [(2027, 3, 22)],
            [HinduMonth.Vaishakha] = [(2026, 5, 30)],
        };

        (int Year, int Month, int Day)[] adhiPoyaPins = [(2023, 8, 30), (2026, 5, 1)];

        var poyaDays = new List<MovableHoliday>();

        foreach (var entry in poyaNames)
        {
            var month = entry.Key;
            var name = entry.Value;
            var pins = poyaPins.TryGetValue(month, out var p) ? p : [];
            Func<int, IReadOnlyList<DateTime>> poya = year => Pinned(year, pins,
                () => FindFestivalDates(year, month, 15, DayRule.FullMoonEvening, Place.Colombo).ToList());

            poyaDays.Add(new MovableHoliday($"{name} Full Moon Poya Day", HolidayType.Religious, poya, isEstimated: true));

            // Vesak is a two-day holiday.
            if (month == HinduMonth.Vaishakha)
                poyaDays.Add(new MovableHoliday("Day after Vesak Full Moon Poya Day", HolidayType.Religious,
                    year => poya(year).Select(date => date.AddDays(1)).Where(date => date.Year == year).ToList(), isEstimated: true));
        }

        // The full moon of an intercalary month, roughly one year in three.
        poyaDays.Add(new MovableHoliday("Adhi Full Moon Poya Day", HolidayType.Religious,
            year => Pinned(year, adhiPoyaPins,
                () => FindFestivalDates(year, null, 15, DayRule.FullMoonEvening, Place.Colombo, adhika: true).ToList()),
            isEstimated: true));

        Add(d, "LK", poyaDays);
    }

    // ── Builders ────────────────────────────────────────────────────

    private static (int Year, int Month, int Day) Pin(int year, int month, int day) => (year, month, day);

    /// <summary>An estimated rule whose published dates override the computation in the pinned years.</summary>
    private static MovableHoliday Indic(
        string name, HolidayType type, Func<int, DateTime?> compute, params (int Year, int Month, int Day)[] pins)
        => new(name, type,
            year => Pinned(year, pins, () => compute(year) is { } date ? [date] : []),
            isEstimated: true);

    private static IReadOnlyList<DateTime> Pinned(
        int year, (int Year, int Month, int Day)[] pins, Func<IReadOnlyList<DateTime>> compute)
    {
        foreach (var pin in pins)
            if (pin.Year == year)
                return [new DateTime(pin.Year, pin.Month, pin.Day)];

        return compute();
    }
}
