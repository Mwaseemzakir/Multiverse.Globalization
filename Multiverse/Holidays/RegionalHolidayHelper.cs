namespace Multiverse.Globalization.Holidays;

/// <summary>
/// Holidays observed in a single subdivision on top of the national calendar, and national
/// holidays a subdivision does not observe, keyed by ISO 3166-2 code. Coverage: the 16 German
/// states, Canadian provinces, the best-known US state holidays, Australia's state-specific
/// King's Birthday, the Swiss cantons that do not observe Good Friday or Easter/Whit Monday, and
/// the bank holidays of Scotland and Northern Ireland (the national UK calendar is England and Wales).
/// <para>
/// US state holidays are state-government closures; private employers are not obliged to
/// observe them. Holidays observed only in some municipalities of a subdivision (Assumption
/// Day in Catholic Bavarian communities, Corpus Christi in parts of Saxony and Thuringia) are
/// not included.
/// </para>
/// </summary>
public static class RegionalHolidayHelper
{
    private static readonly Dictionary<string, HashSet<string>> _exclusions = InitializeExclusions();
    private static readonly Dictionary<string, List<MovableHoliday>> _data = InitializeData();

    // Subdivisions whose government observes weekend holidays differently from the country as
    // a whole. Texas does not move a state holiday that falls on a weekend to another day, so
    // its calendar uses no substitute days even though the federal (national) US rule does.
    private static readonly Dictionary<string, HolidayObservanceRule> _observanceRules =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["US-TX"] = HolidayObservanceRule.None,
        };

    /// <summary>All regional holiday rules keyed by ISO 3166-2 subdivision code.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<MovableHoliday>> All => _allView.Value;

    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<MovableHoliday>>> _allView =
        new(() => ReadOnly.OfLists(_data));

    /// <summary>
    /// National holidays (by name) that a subdivision does not observe, keyed by ISO 3166-2
    /// code — e.g. "CH-VS" does not observe Good Friday, Easter Monday, or Whit Monday.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyCollection<string>> Exclusions => _exclusionsView.Value;

    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyCollection<string>>> _exclusionsView =
        new(() => ReadOnly.OfSets(_exclusions));

    internal static IReadOnlyCollection<string> GetExclusionsForSubdivision(string subdivisionCode)
    {
        if (string.IsNullOrWhiteSpace(subdivisionCode))
            return [];

        return Exclusions.TryGetValue(subdivisionCode.ToUpperInvariant(), out var names)
            ? names
            : [];
    }

    /// <summary>
    /// The weekend-substitution rule a subdivision applies in place of its country's, or null
    /// when it follows the country.
    /// </summary>
    internal static HolidayObservanceRule? GetObservanceRuleOverride(string subdivisionCode)
    {
        if (string.IsNullOrWhiteSpace(subdivisionCode))
            return null;

        return _observanceRules.TryGetValue(subdivisionCode.ToUpperInvariant(), out var rule) ? rule : null;
    }

    internal static IReadOnlyList<MovableHoliday> GetHolidaysForSubdivision(string subdivisionCode)
    {
        if (string.IsNullOrWhiteSpace(subdivisionCode))
            return [];

        return _data.TryGetValue(subdivisionCode.ToUpperInvariant(), out var list)
            ? list.AsReadOnly()
            : new List<MovableHoliday>();
    }

    private static Dictionary<string, List<MovableHoliday>> InitializeData()
    {
        var d = new Dictionary<string, List<MovableHoliday>>(StringComparer.OrdinalIgnoreCase);

        // ══════════════════════════════════════════════════════════════
        //  Germany — Länder
        // ══════════════════════════════════════════════════════════════

        Add(d, ["DE-BW", "DE-BY", "DE-ST"], Fixed("Epiphany", 1, 6, HolidayType.Religious));
        Add(d, ["DE-BE"], Fixed("International Women's Day", 3, 8, HolidayType.Public, fromYear: 2019));
        Add(d, ["DE-MV"], Fixed("International Women's Day", 3, 8, HolidayType.Public, fromYear: 2023));
        Add(d, ["DE-BW", "DE-BY", "DE-HE", "DE-NW", "DE-RP", "DE-SL"],
            Easter("Corpus Christi", 60, HolidayType.Religious));
        Add(d, ["DE-SL"], Fixed("Assumption Day", 8, 15, HolidayType.Religious));
        Add(d, ["DE-TH"], Fixed("World Children's Day", 9, 20, HolidayType.Public, fromYear: 2019));
        Add(d, ["DE-BB", "DE-MV", "DE-SN", "DE-ST", "DE-TH"], Fixed("Reformation Day", 10, 31, HolidayType.Religious));
        Add(d, ["DE-HB", "DE-HH", "DE-NI", "DE-SH"], Fixed("Reformation Day", 10, 31, HolidayType.Religious, fromYear: 2018));
        Add(d, ["DE-BW", "DE-BY", "DE-NW", "DE-RP", "DE-SL"], Fixed("All Saints' Day", 11, 1, HolidayType.Religious));
        Add(d, ["DE-SN"], Rule("Day of Repentance and Prayer", HolidayType.Religious,
            // The Wednesday before November 23.
            year => MovableHoliday.LastWeekdayBefore(year, 11, 22, DayOfWeek.Wednesday)));

        // ══════════════════════════════════════════════════════════════
        //  Canada — provinces
        // ══════════════════════════════════════════════════════════════

        Add(d, ["CA-AB", "CA-NB", "CA-ON", "CA-SK"], ThirdMondayOfFebruary("Family Day"));
        // British Columbia introduced Family Day in 2013 on the second Monday and moved it to
        // the third Monday in 2019.
        Add(d, ["CA-BC"], new MovableHoliday("Family Day", HolidayType.Public, year => year switch
        {
            < 2013 => null,
            < 2019 => MovableHoliday.NthWeekdayOfMonth(year, 2, DayOfWeek.Monday, 2),
            _ => MovableHoliday.NthWeekdayOfMonth(year, 2, DayOfWeek.Monday, 3)
        }));
        Add(d, ["CA-MB"], ThirdMondayOfFebruary("Louis Riel Day"));
        Add(d, ["CA-PE"], ThirdMondayOfFebruary("Islander Day"));
        Add(d, ["CA-NS"], ThirdMondayOfFebruary("Heritage Day"));
        Add(d, ["CA-QC"], Fixed("Saint-Jean-Baptiste Day", 6, 24, HolidayType.National));
        Add(d, ["CA-BC"], FirstMondayOfAugust("British Columbia Day"));
        Add(d, ["CA-SK"], FirstMondayOfAugust("Saskatchewan Day"));
        Add(d, ["CA-NB"], FirstMondayOfAugust("New Brunswick Day"));

        // ══════════════════════════════════════════════════════════════
        //  United States — state holidays
        // ══════════════════════════════════════════════════════════════

        Add(d, ["US-MA", "US-ME"], Rule("Patriots' Day", HolidayType.Public,
            year => MovableHoliday.NthWeekdayOfMonth(year, 4, DayOfWeek.Monday, 3)));
        Add(d, ["US-TX"], Fixed("Texas Independence Day", 3, 2, HolidayType.Public));
        Add(d, ["US-TX"], Fixed("San Jacinto Day", 4, 21, HolidayType.Public));
        Add(d, ["US-TX"], Fixed("Lyndon Baines Johnson Day", 8, 27, HolidayType.Public));
        Add(d, ["US-CA"], Fixed("César Chávez Day", 3, 31, HolidayType.Public));
        Add(d, ["US-HI"], Fixed("Prince Jonah Kūhiō Kalanianaʻole Day", 3, 26, HolidayType.Public));
        Add(d, ["US-HI"], Fixed("King Kamehameha I Day", 6, 11, HolidayType.Public));
        Add(d, ["US-HI"], Rule("Statehood Day", HolidayType.Public,
            year => MovableHoliday.NthWeekdayOfMonth(year, 8, DayOfWeek.Friday, 3)));
        Add(d, ["US-UT"], Fixed("Pioneer Day", 7, 24, HolidayType.Public));
        Add(d, ["US-LA"], Easter("Mardi Gras", -47, HolidayType.Public));
        Add(d, ["US-AK"], Rule("Seward's Day", HolidayType.Public,
            year => MovableHoliday.LastWeekdayOfMonth(year, 3, DayOfWeek.Monday)));
        Add(d, ["US-AK"], Fixed("Alaska Day", 10, 18, HolidayType.Public));
        Add(d, ["US-DC"], Fixed("DC Emancipation Day", 4, 16, HolidayType.Public));
        Add(d, ["US-VT"], Rule("Town Meeting Day", HolidayType.Public,
            year => MovableHoliday.NthWeekdayOfMonth(year, 3, DayOfWeek.Tuesday, 1)));
        Add(d, ["US-VT"], Fixed("Bennington Battle Day", 8, 16, HolidayType.Public));
        Add(d, ["US-NV"], Rule("Nevada Day", HolidayType.Public,
            year => MovableHoliday.LastWeekdayOfMonth(year, 10, DayOfWeek.Friday)));
        Add(d, ["US-CT", "US-IL", "US-NY"], Fixed("Lincoln's Birthday", 2, 12, HolidayType.Public));

        // ══════════════════════════════════════════════════════════════
        //  United Kingdom — bank holidays outside England and Wales
        // ══════════════════════════════════════════════════════════════

        // The national GB calendar is England and Wales. Northern Ireland adds two days; Scotland
        // adds 2 January and St Andrew's Day, has no Easter Monday, and takes its summer bank
        // holiday on the first Monday of August instead of the last (excluded below).
        // Source: https://www.gov.uk/bank-holidays
        Add(d, ["GB-NIR"], Fixed("St. Patrick's Day", 3, 17, HolidayType.Bank));
        Add(d, ["GB-NIR"], Fixed("Battle of the Boyne", 7, 12, HolidayType.Bank));
        Add(d, ["GB-SCT"], Fixed("2nd January", 1, 2, HolidayType.Bank));
        Add(d, ["GB-SCT"], FirstMondayOfAugust("Summer Bank Holiday", HolidayType.Bank));
        Add(d, ["GB-SCT"], Fixed("St. Andrew's Day", 11, 30, HolidayType.Bank));

        // ══════════════════════════════════════════════════════════════
        //  Australia — King's Birthday outside the June states
        // ══════════════════════════════════════════════════════════════

        // The national rule is the second Monday in June (NSW, VIC, SA, TAS, ACT, NT).
        // Western Australia sets the day by proclamation — customarily the last Monday in
        // September, but not always (23 September 2024) — so its rule is flagged estimated.
        // Queensland has used the first Monday in October since 2016.
        Add(d, ["AU-WA"], Sovereign(WesternAustraliaSovereignsBirthday, isQueen: true, isEstimated: true));
        Add(d, ["AU-WA"], Sovereign(WesternAustraliaSovereignsBirthday, isQueen: false, isEstimated: true));
        Add(d, ["AU-QLD"], Sovereign(QueenslandSovereignsBirthday, isQueen: true));
        Add(d, ["AU-QLD"], Sovereign(QueenslandSovereignsBirthday, isQueen: false));

        return d;
    }

    private static Dictionary<string, HashSet<string>> InitializeExclusions()
    {
        var e = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            // Australia: WA and QLD replace the June date with their own (see above).
            ["AU-WA"] = ["Queen's Birthday", "King's Birthday"],
            ["AU-QLD"] = ["Queen's Birthday", "King's Birthday"],

            // Switzerland: Ticino does not observe Good Friday; Valais observes none of the
            // Easter-cycle Mondays nor Good Friday.
            ["CH-TI"] = ["Good Friday"],
            ["CH-VS"] = ["Good Friday", "Easter Monday", "Whit Monday"],

            // Scotland: no Easter Monday, and its own Summer Bank Holiday replaces the
            // last-Monday-of-August one (added back above on the first Monday).
            ["GB-SCT"] = ["Easter Monday", "Summer Bank Holiday"],
        };

        foreach (var key in e.Keys.ToList())
            e[key] = new HashSet<string>(e[key], StringComparer.OrdinalIgnoreCase);

        return e;
    }

    private static DateTime QueenslandSovereignsBirthday(int year)
        => year >= 2016
            ? MovableHoliday.NthWeekdayOfMonth(year, 10, DayOfWeek.Monday, 1)
            : MovableHoliday.NthWeekdayOfMonth(year, 6, DayOfWeek.Monday, 2);

    /// <summary>Proclaimed dates that depart from WA's customary last Monday in September.</summary>
    private static DateTime WesternAustraliaSovereignsBirthday(int year)
        => year == 2024
            ? new DateTime(2024, 9, 23)
            : MovableHoliday.LastWeekdayOfMonth(year, 9, DayOfWeek.Monday);

    /// <summary>The sovereign's birthday: "Queen's Birthday" to 2022, "King's Birthday" from 2023.</summary>
    private static MovableHoliday Sovereign(Func<int, DateTime> rule, bool isQueen, bool isEstimated = false)
        => new(isQueen ? "Queen's Birthday" : "King's Birthday", HolidayType.Public,
            year => (year <= 2022) == isQueen ? [rule(year)] : [], isEstimated);

    // ── Builders ────────────────────────────────────────────────────

    private static void Add(Dictionary<string, List<MovableHoliday>> d, string[] codes, MovableHoliday holiday)
    {
        foreach (var code in codes)
        {
            if (!d.TryGetValue(code, out var list))
            {
                list = [];
                d[code] = list;
            }

            list.Add(holiday);
        }
    }

    private static MovableHoliday Rule(string name, HolidayType type, Func<int, DateTime?> rule)
        => new(name, type, rule);

    private static MovableHoliday Fixed(string name, int month, int day, HolidayType type, int fromYear = 0)
        => new(name, type, year => year >= fromYear ? new DateTime(year, month, day) : null);

    private static MovableHoliday Easter(string name, int offsetDays, HolidayType type)
        => new(name, type, year => MovableHoliday.ComputeEasterSunday(year).AddDays(offsetDays));

    private static MovableHoliday ThirdMondayOfFebruary(string name, int fromYear = 0)
        => new(name, HolidayType.Public,
            year => year >= fromYear ? MovableHoliday.NthWeekdayOfMonth(year, 2, DayOfWeek.Monday, 3) : null);

    private static MovableHoliday FirstMondayOfAugust(string name, HolidayType type = HolidayType.Public)
        => new(name, type, year => MovableHoliday.NthWeekdayOfMonth(year, 8, DayOfWeek.Monday, 1));
}
