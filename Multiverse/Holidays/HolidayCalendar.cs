using Multiverse.Globalization.Countries;

namespace Multiverse.Globalization.Holidays;

/// <summary>
/// Year-aware holiday resolution and working-day arithmetic for a country, or for one of its
/// subdivisions (a German state, a Canadian province, a US state) where regional holidays apply
/// on top of the national ones and some national holidays may not be observed at all.
/// <para>
/// Obtain the national calendar from <see cref="Country.HolidayCalendar"/> and a regional one
/// from <see cref="Country.GetHolidayCalendar(string)"/>. The business-day methods on
/// <see cref="Country"/> delegate to the national calendar.
/// </para>
/// </summary>
public sealed class HolidayCalendar
{
    /// <summary>
    /// Upper bound on the days the working-day search will step through before giving up,
    /// so a country configured with no working days cannot spin forever.
    /// </summary>
    private const int MaxBusinessDaySearchDays = 4000;

    private const int MinYear = 1583;
    private const int MaxYear = 9999;

    /// <summary>
    /// Years kept per cache. Calendars live for the life of the process — one per country and
    /// per subdivision asked for — and the year comes from the caller, so an unbounded cache
    /// would let anyone walking 1583–9999 across every calendar exhaust memory.
    /// </summary>
    private const int MaxCachedYears = 16;

    private readonly Dictionary<int, IReadOnlyList<HolidayOccurrence>> _holidaysByYear = [];
    private readonly Dictionary<int, HashSet<DateTime>> _daysOffByYear = [];
    private readonly object _cacheLock = new();

    internal HolidayCalendar(Country country, Subdivision? subdivision)
    {
        Country = country ?? throw new ArgumentNullException(nameof(country));
        Subdivision = subdivision;
        RegionalHolidays = subdivision is null
            ? []
            : RegionalHolidayHelper.GetHolidaysForSubdivision(subdivision.Code);
        ExcludedNationalHolidays = subdivision is null
            ? []
            : RegionalHolidayHelper.GetExclusionsForSubdivision(subdivision.Code);
        ObservanceRule = subdivision is null
            ? country.ObservanceRule
            : RegionalHolidayHelper.GetObservanceRuleOverride(subdivision.Code) ?? country.ObservanceRule;
    }

    /// <summary>The country whose national holidays and weekend this calendar applies.</summary>
    public Country Country { get; }

    /// <summary>The subdivision whose regional holidays are added, or null for the national calendar.</summary>
    public Subdivision? Subdivision { get; }

    /// <summary>
    /// Holidays observed only in <see cref="Subdivision"/>, in addition to the national ones.
    /// Empty for the national calendar.
    /// </summary>
    public IReadOnlyList<MovableHoliday> RegionalHolidays { get; }

    /// <summary>
    /// Names of national holidays that <see cref="Subdivision"/> does not observe — Good Friday
    /// in Ticino, for instance. Empty for the national calendar.
    /// </summary>
    public IReadOnlyCollection<string> ExcludedNationalHolidays { get; }

    /// <summary>Days of the week that form the weekend — the country's own weekend.</summary>
    public IReadOnlyList<DayOfWeek> WeekendDays => Country.WeekendDays;

    /// <summary>
    /// The rule applied when a holiday lands on a weekend — the country's own rule, unless the
    /// subdivision's government follows another (Texas does not move weekend holidays).
    /// </summary>
    public HolidayObservanceRule ObservanceRule { get; }

    // ── Holidays ────────────────────────────────────────────────────

    /// <summary>
    /// Returns every holiday observed during the given year — national fixed and movable
    /// holidays plus any regional ones — resolved to concrete dates and ordered chronologically.
    /// Where the country applies a substitute-day rule, each occurrence also carries the
    /// <see cref="HolidayOccurrence.ObservedDate"/> the day off is actually taken.
    /// </summary>
    /// <param name="year">The calendar year, 1583–9999 (the range over which Easter is computable).</param>
    public IReadOnlyList<HolidayOccurrence> GetHolidays(int year)
    {
        if (year < MinYear || year > MaxYear)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1583 and 9999.");

        lock (_cacheLock)
        {
            if (_holidaysByYear.TryGetValue(year, out var cached))
                return cached;

            var resolved = ResolveHolidays(year);
            MakeRoom(_holidaysByYear, year);
            _holidaysByYear[year] = resolved;
            return resolved;
        }
    }

    /// <summary>
    /// Returns every holiday observed between two dates inclusive, spanning year boundaries.
    /// Occurrences are matched on their <see cref="HolidayOccurrence.ObservedDate"/>.
    /// </summary>
    /// <param name="from">Start of the range, inclusive.</param>
    /// <param name="to">End of the range, inclusive.</param>
    public IReadOnlyList<HolidayOccurrence> GetHolidays(DateTime from, DateTime to)
    {
        if (to.Date < from.Date)
            throw new ArgumentException("The end of the range must not precede its start.", nameof(to));

        var results = new List<HolidayOccurrence>();

        // A substitute day can cross a year boundary — New Year's Day 2028 falls on a Saturday
        // and the US observes it on Friday, December 31, 2027 — so the neighbouring years are
        // resolved too and matched on their observed dates.
        for (var year = Math.Max(MinYear, from.Year - 1); year <= Math.Min(MaxYear, to.Year + 1); year++)
            results.AddRange(GetHolidays(year)
                .Where(h => h.ObservedDate >= from.Date && h.ObservedDate <= to.Date));

        return results
            .OrderBy(h => h.ObservedDate)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Checks whether the given date is a day off — a holiday on its own date, or a substitute
    /// day standing in for one that fell on a weekend. <see cref="HolidayType.Observance"/>
    /// entries are commemorations rather than days off and are excluded.
    /// </summary>
    public bool IsHoliday(DateTime date)
    {
        var target = date.Date;
        return GetDaysOff(target.Year).Contains(target);
    }

    /// <summary>
    /// The observed dates of every day-off holiday that falls in a year, substitute days carried
    /// over from the neighbouring years included. Working-day arithmetic asks this once per day
    /// it steps over, so it is a set lookup rather than a fresh range query each time.
    /// </summary>
    private HashSet<DateTime> GetDaysOff(int year)
    {
        lock (_cacheLock)
        {
            if (_daysOffByYear.TryGetValue(year, out var cached))
                return cached;

            var daysOff = new HashSet<DateTime>(
                GetHolidays(new DateTime(year, 1, 1), new DateTime(year, 12, 31))
                    .Where(h => IsDayOff(h.Type))
                    .Select(h => h.ObservedDate));

            MakeRoom(_daysOffByYear, year);
            _daysOffByYear[year] = daysOff;
            return daysOff;
        }
    }

    /// <summary>Keeps a per-year cache within <see cref="MaxCachedYears"/> by dropping the year farthest away.</summary>
    private static void MakeRoom<T>(Dictionary<int, T> cache, int year)
    {
        if (cache.Count < MaxCachedYears)
            return;

        var farthest = cache.Keys.OrderByDescending(y => Math.Abs(y - year)).First();
        cache.Remove(farthest);
    }

    /// <summary>
    /// Returns the holidays observed on the given date, including a substitute day carried over
    /// from a neighbouring year.
    /// </summary>
    public IReadOnlyList<HolidayOccurrence> GetHolidaysOn(DateTime date)
    {
        var target = date.Date;
        return GetHolidays(target, target);
    }

    // ── Working days ────────────────────────────────────────────────

    /// <summary>Checks whether the given date falls on the weekend.</summary>
    public bool IsWeekend(DateTime date) => Country.IsWeekend(date);

    /// <summary>Checks whether the given date is neither a weekend day nor a holiday.</summary>
    public bool IsWorkingDay(DateTime date) => !IsWeekend(date) && !IsHoliday(date);

    /// <summary>Returns the first working day strictly after the given date.</summary>
    public DateTime NextWorkingDay(DateTime date) => StepToWorkingDay(date, +1);

    /// <summary>Returns the last working day strictly before the given date.</summary>
    public DateTime PreviousWorkingDay(DateTime date) => StepToWorkingDay(date, -1);

    /// <summary>
    /// Advances a date by a number of working days, skipping weekends and holidays.
    /// A negative count walks backwards. Zero returns the date unchanged, even if it is not
    /// itself a working day.
    /// </summary>
    /// <param name="date">The starting date.</param>
    /// <param name="businessDays">Working days to add; may be negative.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The result would fall outside the range of <see cref="DateTime"/>.
    /// </exception>
    public DateTime AddBusinessDays(DateTime date, int businessDays)
    {
        if (businessDays == 0)
            return date.Date;

        // Each business day takes at least one calendar day, so a count larger than the days
        // left before DateTime runs out can never succeed; refuse it up front instead of walking
        // millions of days first. (long arithmetic: Math.Abs(int.MinValue) would overflow.)
        long remaining = Math.Abs((long)businessDays);
        var current = date.Date;
        var available = businessDays > 0
            ? (DateTime.MaxValue.Date - current).Days
            : (current - DateTime.MinValue.Date).Days;

        if (remaining > available)
            throw new ArgumentOutOfRangeException(nameof(businessDays), "The result would fall outside the supported date range.");

        while (remaining > 0)
        {
            current = businessDays > 0
                ? NextWorkingDay(current)
                : PreviousWorkingDay(current);

            remaining--;
        }

        return current;
    }

    /// <summary>
    /// Counts the working days in a date range, including both endpoints when they are
    /// themselves working days.
    /// </summary>
    /// <param name="from">Start of the range, inclusive.</param>
    /// <param name="to">End of the range, inclusive.</param>
    public int CountBusinessDays(DateTime from, DateTime to)
    {
        if (to.Date < from.Date)
            throw new ArgumentException("The end of the range must not precede its start.", nameof(to));

        var count = 0;
        var last = to.Date;

        // Stop on the last day rather than stepping past it: one day beyond DateTime.MaxValue
        // would throw.
        for (var day = from.Date; ; day = day.AddDays(1))
        {
            if (IsWorkingDay(day))
                count++;

            if (day == last)
                return count;
        }
    }

    /// <inheritdoc/>
    public override string ToString() => Subdivision is null
        ? $"{Country.Name} ({Country.Alpha2Code})"
        : $"{Subdivision.Name}, {Country.Name} ({Subdivision.Code})";

    // ── Resolution ──────────────────────────────────────────────────

    private DateTime StepToWorkingDay(DateTime date, int step)
    {
        var candidate = date.Date.AddDays(step);

        for (var i = 0; i < MaxBusinessDaySearchDays; i++)
        {
            if (IsWorkingDay(candidate))
                return candidate;

            candidate = candidate.AddDays(step);
        }

        throw new InvalidOperationException(
            $"{this} has no working day within {MaxBusinessDaySearchDays} days of {date:yyyy-MM-dd}.");
    }

    /// <summary>
    /// Whether a holiday of this type closes offices. Observances are commemorations — they are
    /// neither days off nor eligible for a substitute day when they fall on a weekend.
    /// </summary>
    internal static bool IsDayOff(HolidayType type) => type != HolidayType.Observance;

    /// <summary>
    /// Materialises the fixed, movable, and regional holidays for a year, then applies the
    /// substitute-day rule in date order so that a shifted holiday never lands on a day already
    /// taken by another one.
    /// </summary>
    private IReadOnlyList<HolidayOccurrence> ResolveHolidays(int year)
    {
        var dated = new List<Entry>();
        var movableNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var movable in Country.MovableHolidays)
        {
            if (IsExcluded(movable.Name))
                continue;

            // An Islamic holiday can fall twice in one Gregorian year, so every date counts.
            foreach (var date in movable.GetDates(year))
            {
                movableNames.Add(movable.Name);
                dated.Add(new Entry(movable.Name, date.Date, movable.Type, true, movable.IsEstimated, null));
            }
        }

        foreach (var holiday in Country.Holidays)
        {
            // Several countries list a holiday both as a fixed date (a snapshot of one year)
            // and as a movable rule — US Thanksgiving is in both. The rule is the accurate one,
            // so the fixed entry is dropped rather than reported as a second holiday.
            if (movableNames.Contains(holiday.Name))
                continue;

            if (IsExcluded(holiday.Name))
                continue;

            // February 29 entries simply do not occur in a common year.
            if (holiday.Day > DateTime.DaysInMonth(year, holiday.Month))
                continue;

            dated.Add(new Entry(holiday.Name, holiday.GetDate(year), holiday.Type, false, false, null));
        }

        foreach (var regional in RegionalHolidays)
            foreach (var date in regional.GetDates(year))
                dated.Add(new Entry(regional.Name, date.Date, regional.Type, true, regional.IsEstimated, Subdivision!.Code));

        var rule = ObservanceRule;

        // Days already off on their own date are reserved up front. Otherwise a Sunday holiday
        // processed first would claim Monday, and the Monday holiday processed next would then
        // share it — leaving the working day after both wrongly open.
        var taken = new HashSet<DateTime>(dated
            .Where(e => IsDayOff(e.Type) && !IsWeekend(e.Date))
            .Select(e => e.Date));
        var occurrences = new List<HolidayOccurrence>(dated.Count);

        foreach (var entry in dated.OrderBy(d => d.Date).ThenBy(d => d.Name, StringComparer.Ordinal))
        {
            var observed = IsDayOff(entry.Type)
                ? ApplyObservanceRule(entry.Date, rule, taken)
                : entry.Date;

            if (IsDayOff(entry.Type))
                taken.Add(observed);

            occurrences.Add(new HolidayOccurrence(
                entry.Name, entry.Date, observed, entry.Type, entry.IsMovable, entry.IsEstimated, entry.SubdivisionCode));
        }

        return occurrences
            .OrderBy(h => h.ObservedDate)
            .ToList()
            .AsReadOnly();
    }

    private bool IsExcluded(string nationalHolidayName)
    {
        foreach (var excluded in ExcludedNationalHolidays)
            if (string.Equals(excluded, nationalHolidayName, StringComparison.OrdinalIgnoreCase))
                return true;

        return false;
    }

    /// <summary>
    /// Moves a holiday off the weekend according to <paramref name="rule"/>, stepping past any
    /// date already claimed by an earlier holiday — the reason the UK can end up with a Tuesday
    /// substitute when Christmas Day and Boxing Day both fall on a weekend.
    /// </summary>
    private DateTime ApplyObservanceRule(DateTime date, HolidayObservanceRule rule, HashSet<DateTime> taken)
    {
        // Only a weekend triggers a substitute day. Two holidays genuinely sharing a weekday
        // are left where they are — that is a real calendar, not a collision to resolve.
        if (rule == HolidayObservanceRule.None || !IsWeekend(date))
            return date;

        if (rule == HolidayObservanceRule.NextWorkingDayIfSunday && date.DayOfWeek != DayOfWeek.Sunday)
            return date;

        // The US rule pulls a Saturday holiday back to the Friday before it.
        if (rule == HolidayObservanceRule.NearestWorkingDay && date.DayOfWeek == DayOfWeek.Saturday)
        {
            var backwards = date.AddDays(-1);

            for (var i = 0; i < MaxBusinessDaySearchDays; i++)
            {
                if (!IsWeekend(backwards) && !taken.Contains(backwards))
                    return backwards;

                backwards = backwards.AddDays(-1);
            }
        }

        var forwards = date;

        for (var i = 0; i < MaxBusinessDaySearchDays; i++)
        {
            forwards = forwards.AddDays(1);

            if (!IsWeekend(forwards) && !taken.Contains(forwards))
                return forwards;
        }

        // No free working day was found; leave the holiday on its calendar date.
        return date;
    }

    private readonly struct Entry(
        string name, DateTime date, HolidayType type, bool isMovable, bool isEstimated, string? subdivisionCode)
    {
        public string Name { get; } = name;
        public DateTime Date { get; } = date;
        public HolidayType Type { get; } = type;
        public bool IsMovable { get; } = isMovable;
        public bool IsEstimated { get; } = isEstimated;
        public string? SubdivisionCode { get; } = subdivisionCode;
    }
}
