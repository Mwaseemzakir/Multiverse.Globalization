namespace Multiverse.Globalization.Countries;

/// <summary>
/// Year-aware holiday resolution and working-day arithmetic for a country, combining its
/// fixed holidays, movable holidays, weekend, and substitute-day rule.
/// </summary>
public sealed partial class Country
{
    private readonly Dictionary<string, HolidayCalendar> _regionalCalendars = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _regionalCalendarsLock = new();

    // ── Weekends ────────────────────────────────────────────────────

    /// <summary>
    /// Days of the week that form the weekend in this country. Saturday and Sunday for most
    /// of the world; Friday and Saturday across much of the Middle East and North Africa.
    /// </summary>
    public IReadOnlyList<DayOfWeek> WeekendDays
        => field ??= WeekendHelper.GetWeekendDaysForCountry(Alpha2Code);

    /// <summary>Checks whether the given date falls on this country's weekend.</summary>
    public bool IsWeekend(DateTime date)
    {
        var day = date.DayOfWeek;

        foreach (var weekendDay in WeekendDays)
            if (weekendDay == day)
                return true;

        return false;
    }

    // ── Calendars ───────────────────────────────────────────────────

    /// <summary>
    /// The national holiday calendar: fixed and movable holidays, weekend, and substitute-day
    /// rule. The holiday and working-day methods on <see cref="Country"/> delegate to it.
    /// </summary>
    public HolidayCalendar HolidayCalendar => field ??= new HolidayCalendar(this, null);

    /// <summary>
    /// Returns the holiday calendar for one of this country's subdivisions, adding its regional
    /// holidays — Corpus Christi in Bavaria, Family Day in Ontario, Patriots' Day in
    /// Massachusetts — to the national ones.
    /// </summary>
    /// <param name="subdivisionCode">
    /// ISO 3166-2 code with or without the country prefix, e.g. "DE-BY" or "BY".
    /// </param>
    /// <exception cref="ArgumentNullException">The code is null or blank.</exception>
    /// <exception cref="ArgumentException">The code is not a subdivision of this country.</exception>
    public HolidayCalendar GetHolidayCalendar(string subdivisionCode)
    {
        if (string.IsNullOrWhiteSpace(subdivisionCode))
            throw new ArgumentNullException(nameof(subdivisionCode));

        var code = subdivisionCode.Trim();

        if (code.IndexOf('-') < 0)
            code = $"{Alpha2Code}-{code}";

        var subdivision = Subdivisions.FirstOrDefault(s => string.Equals(s.Code, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(
                $"'{subdivisionCode}' is not a known subdivision of {Name} ({Alpha2Code}).", nameof(subdivisionCode));

        lock (_regionalCalendarsLock)
        {
            if (!_regionalCalendars.TryGetValue(subdivision.Code, out var calendar))
            {
                calendar = new HolidayCalendar(this, subdivision);
                _regionalCalendars[subdivision.Code] = calendar;
            }

            return calendar;
        }
    }

    // ── Holidays for a year ─────────────────────────────────────────

    /// <summary>
    /// The rule this country applies when a public holiday lands on a weekend.
    /// </summary>
    public HolidayObservanceRule ObservanceRule
        => HolidayObservanceHelper.GetRuleForCountry(Alpha2Code);

    /// <summary>
    /// Returns every national holiday observed in this country during the given year — fixed
    /// and movable alike — resolved to concrete dates and ordered chronologically. Where the
    /// country applies a substitute-day rule, each occurrence also carries the
    /// <see cref="HolidayOccurrence.ObservedDate"/> the day off is actually taken.
    /// Use <see cref="GetHolidayCalendar(string)"/> to include regional holidays.
    /// </summary>
    /// <param name="year">The calendar year, 1583–9999 (the range over which Easter is computable).</param>
    public IReadOnlyList<HolidayOccurrence> GetHolidays(int year) => HolidayCalendar.GetHolidays(year);

    /// <summary>
    /// Returns every holiday observed between two dates inclusive, spanning year boundaries.
    /// Occurrences are matched on their <see cref="HolidayOccurrence.ObservedDate"/>.
    /// </summary>
    /// <param name="from">Start of the range, inclusive.</param>
    /// <param name="to">End of the range, inclusive.</param>
    public IReadOnlyList<HolidayOccurrence> GetHolidays(DateTime from, DateTime to) => HolidayCalendar.GetHolidays(from, to);

    /// <summary>
    /// Checks whether the given date is a day off in this country — a public holiday on its own
    /// date, or a substitute day standing in for one that fell on a weekend.
    /// <para>
    /// Unlike <see cref="IsPublicHoliday"/> this is year-aware and includes movable holidays,
    /// so Easter Monday, Thanksgiving, and Eid al-Fitr are recognised.
    /// </para>
    /// <para>
    /// <see cref="HolidayType.Observance"/> entries are commemorations rather than days off
    /// (Easter Sunday in the US, for instance) and are excluded. Use <see cref="GetHolidaysOn"/>
    /// to see everything falling on a date.
    /// </para>
    /// </summary>
    public bool IsHoliday(DateTime date) => HolidayCalendar.IsHoliday(date);

    /// <summary>
    /// Returns the holidays observed on the given date, resolved for that date's year.
    /// </summary>
    public IReadOnlyList<HolidayOccurrence> GetHolidaysOn(DateTime date) => HolidayCalendar.GetHolidaysOn(date);

    // ── Working days ────────────────────────────────────────────────

    /// <summary>
    /// Checks whether the given date is a working day — neither a weekend day
    /// nor a public holiday in this country.
    /// </summary>
    public bool IsWorkingDay(DateTime date) => HolidayCalendar.IsWorkingDay(date);

    /// <summary>Returns the first working day strictly after the given date.</summary>
    public DateTime NextWorkingDay(DateTime date) => HolidayCalendar.NextWorkingDay(date);

    /// <summary>Returns the last working day strictly before the given date.</summary>
    public DateTime PreviousWorkingDay(DateTime date) => HolidayCalendar.PreviousWorkingDay(date);

    /// <summary>
    /// Advances a date by a number of working days, skipping weekends and public holidays.
    /// A negative count walks backwards. Zero returns the date unchanged, even if it is not
    /// itself a working day.
    /// </summary>
    /// <param name="date">The starting date.</param>
    /// <param name="businessDays">Working days to add; may be negative.</param>
    public DateTime AddBusinessDays(DateTime date, int businessDays) => HolidayCalendar.AddBusinessDays(date, businessDays);

    /// <summary>
    /// Counts the working days in a date range, including both endpoints when they are
    /// themselves working days.
    /// </summary>
    /// <param name="from">Start of the range, inclusive.</param>
    /// <param name="to">End of the range, inclusive.</param>
    public int CountBusinessDays(DateTime from, DateTime to) => HolidayCalendar.CountBusinessDays(from, to);
}
