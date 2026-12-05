## 3.0.0: Security Hardening

### Breaking changes
- Helper catalogs are now read-only snapshots. `HolidayHelper.All`, `MovableHolidayHelper.All`,
  `RegionalHolidayHelper.All`, `SubdivisionHelper.All`, `TimeZoneHelper.All` and
  `EmergencyNumberHelper.All` expose `IReadOnlyList<T>` values instead of `List<T>`;
  `RegionalHolidayHelper.Exclusions` exposes `IReadOnlyCollection<string>` instead of `HashSet<string>`;
  `CountryTranslationHelper.All` exposes `IReadOnlyDictionary<string, string>` values. These were
  shared by the whole process, so `HolidayHelper.All["US"].Clear()` used to remove US holidays for every caller.
- Every other list or dictionary the library hands out (`Country.GetAll`, `OfficialLanguages`,
  `BorderingCountries`, `WeekendDays`, `Translations`, `NameAliases`, the code maps, ...) can no
  longer be cast back to an array, `List<T>` or `Dictionary<,>` and modified.
- Phone numbers accept only digits, a leading "+", and spaces, hyphens, dots, slashes and
  parentheses. Text or markup around the digits used to be stripped silently, so
  `"<svg onload=...>(312) 555-1234"` validated as a US number.
- `[ValidPhoneNumber]` and `IsPhoneNumberFor` no longer accept any text for countries without a
  numbering plan on record (Antarctica, Pitcairn, ...); they apply the new `PhoneNumber.IsWellFormed` check.
- Postal codes must be ASCII: `\d` in .NET also matches Arabic-Indic, Devanagari and full-width
  digits, so "١٢٣٤٥" passed as a US ZIP code. VAT numbers must be ASCII too.
- `AddressForm.Validate` messages no longer repeat the entered state or postal code; they are meant
  to be shown in a page.
- `Iban.Parse`, `VatNumber.Parse`, `ParsePhoneNumber` and the IBAN/VAT JSON converters no longer
  put the input in their exception messages. Other lookups quote at most 40 characters of it,
  with line breaks and control characters replaced.

### Fixes
- `Currency.TryParse("0")` (and route/query binding) no longer yields the empty `None` currency, and
  `[ValidCurrency]` / `[ValidLanguage]` reject the `None` sentinels.
- `CountryLocale.FormatAddress` fills each placeholder once: a value of `{country}` is no longer
  expanded, and a line break inside a value can no longer add lines to the label.
- `Country.Search` answers huge search terms immediately instead of spending seconds of CPU on them.
- IBAN, VAT and postal-code input is length-capped before it is scanned.
- `HolidayCalendar` keeps at most 16 years per calendar, so walking every year across every
  subdivision can no longer exhaust memory; `IsHoliday` and the business-day methods use a
  per-year set of days off.
- `CountBusinessDays(..., DateTime.MaxValue)` no longer throws; `AddBusinessDays` with a count
  beyond the calendar (including `int.MinValue`) fails at once with `ArgumentOutOfRangeException`.

### Build
- The publish workflow builds and tests in a job with no secrets and a read-only token; a separate
  job that runs no repository code pushes the packages. Actions are pinned to commit SHAs and
  checkout no longer leaves the token in `.git/config`.

## Islamic & Lunar Holidays, Regional Calendars, IBAN/VAT, Address Forms & Framework Packages

### Islamic & Lunar Holidays
- Eid al-Fitr, Eid al-Adha, Day of Arafah, Islamic New Year, Ashura, Mawlid, Isra and Mi'raj and
  other Hijri-calendar holidays for 65 countries, computed with the Umm al-Qura calendar
- Lunar New Year, Qingming, Dragon Boat, Mid-Autumn, Seollal, Chuseok, Buddha's Birthday and Tết
  for China, Taiwan, Hong Kong, Macau, South Korea, Vietnam, Singapore, Malaysia, Indonesia,
  Brunei and the Philippines
- Movable-holiday coverage rises from 48 to 109 countries; business-day arithmetic now skips Eid
  and Lunar New Year
- `MovableHoliday.IsEstimated` and `HolidayOccurrence.IsEstimated` flag moon-sighting-dependent dates
- `MovableHoliday.GetDates(int)` returns both occurrences when a holiday falls twice in a year
- Public helpers `MovableHoliday.FromHijri`, `FromChineseLunar`, `FromKoreanLunar`, `ComputeQingming`
- South Korea's Buddha's Birthday, previously always `null`, now resolves

### Hindu & Buddhist Holidays
- A dependency-free astronomical Hindu calendar: `HinduCalendar.GetTithi`, `GetMonths` (with
  intercalary months), and `LunarPhases.NextNewMoon/NextFullMoon/GetElongation` (accurate to the minute)
- India: Diwali, Holi, Dussehra, Buddha Purnima
- Singapore and Malaysia: Deepavali (Tamil reckoning); Singapore Vesak Day
- Sri Lanka: all 12–13 full moon Poya days, the day after Vesak, and Deepavali
- Validated against published dates for 2015–2027 (Sri Lanka 2023–2027); published dates the rule
  misses are pinned, and every rule is flagged `IsEstimated`

### Regional Holidays
- New `HolidayCalendar` type; `Country.HolidayCalendar` (national) and
  `Country.GetHolidayCalendar("DE-BY")` (national + regional)
- Regional data for all German states, Canadian provinces, and US state holidays
- `HolidayOccurrence.SubdivisionCode` and `IsRegional`

### Validation
- IBAN: `Iban.Parse/TryParse/IsValid/Validate`, `IbanError`, print formatting, `IbanHelper` (87 countries),
  `Country.IbanFormat`, `UsesIban`, `IsValidIban`
- VAT numbers: `VatNumber.Parse/TryParse/IsValid`, `VatNumberHelper` (EU-27, XI, GB, CH, NO),
  `Country.VatNumberFormat`, `IsValidVatNumber`
- Address forms: `Country.AddressForm` with required fields, localized field labels, state options
  and `Validate(...)`

### Framework Integration
- `Country`, `Currency`, `Language`: `TryParse`, `IParsable<T>` (.NET 7+), and `TypeConverter`
- System.Text.Json converters (.NET 6+), opt-in via `JsonSerializerOptions.AddMultiverseConverters()`
- New packages: `Multiverse.AspNetCore`, `Multiverse.FluentValidation`, `Multiverse.EntityFrameworkCore`
  (tested in `Multiverse.Integrations.Tests`)

### Data Corrections
- United States: Juneteenth National Independence Day (June 19) added as a federal holiday from 2021
- Australia and New Zealand: "Queen's Birthday" becomes "King's Birthday" from 2023; Western
  Australia (late September, by proclamation) and Queensland (first Monday in October) now use
  their own dates instead of the national June date
- United Kingdom: the national calendar is now England and Wales, so St. Patrick's Day is no longer
  a UK-wide holiday. `GetHolidayCalendar("GB-NIR")` adds St. Patrick's Day and the Battle of the
  Boyne; `GetHolidayCalendar("GB-SCT")` adds 2 January and St. Andrew's Day, drops Easter Monday,
  and moves the Summer Bank Holiday to the first Monday of August
- Switzerland: Ticino does not observe Good Friday, and Valais observes neither Good Friday,
  Easter Monday, nor Whit Monday — new `HolidayCalendar.ExcludedNationalHolidays` and
  `RegionalHolidayHelper.Exclusions` let a subdivision drop national holidays
- Languages: lookups accept both ISO 639-2 forms for the 20 languages that have two codes
  ("deu"/"ger", "fra"/"fre", "zho"/"chi"); new `Language.Alpha3BibliographicCode` and
  `Alpha3TerminologyCode`

### Fixes
- A substitute day that crosses a year boundary (US New Year's Day 2028, observed Friday
  December 31, 2027) is now reported by `IsHoliday`, `GetHolidaysOn`, and `GetHolidays(from, to)`
- `Country.Search` matches capitals only from the start of a word ("USA" no longer returns Israel
  and Zambia through Jerusalem and Lusaka), and returns typo matches only when nothing matches as
  typed ("Tokyo" no longer suggests Togo)

## Validation, Formatting, Business Days & Queries

This release turns data the package already shipped into operations. Postal code patterns, phone
formats, and locale separators now validate and format; holidays resolve for a concrete year and
drive working-day arithmetic; and the catalog is queryable without hand-rolled LINQ.

### Validation & Formatting
- `CountryLocale.IsValidPostalCode(string?)` — validates against the country's own pattern, with
  `HasPostalCodes` to distinguish countries that have no postal system
- `CountryLocale.FormatNumber(decimal, int)` — the country's decimal and group separators, independent of ambient culture
- `CountryLocale.FormatAddress(...)` — renders the country's address template, dropping omitted components and the separators they leave behind
- `Country.TryParsePhoneNumber`, `ParsePhoneNumber`, `IsValidPhoneNumber` — parse E.164, international, national, and bare subscriber forms
- New `PhoneNumber` type with `ToE164()`, `ToNational()`, and `ToInternational()`
- `Currency.Format(decimal, CountryLocale?, CurrencySymbolPosition)` — symbol placement plus locale separators
- `Currency.Round`, `ToMinorUnits`, `FromMinorUnits` — money-safe rounding to each currency's minor unit
- New `CurrencySymbolPosition` enum (Prefix, Suffix, None)

### Business Days
- `Country.GetHolidays(int year)` — fixed and movable holidays resolved to concrete dates for a year
- `Country.GetHolidays(DateTime, DateTime)` — holidays across a date range, spanning year boundaries
- `Country.GetHolidaysOn(DateTime)` and `Country.IsHoliday(DateTime)` — year-aware, movable-holiday-aware
- `Country.WeekendDays` and `IsWeekend(DateTime)` — new weekend dataset covering 22 deviations from Saturday–Sunday
- `Country.ObservanceRule` and substitute days — `HolidayOccurrence` now carries `ObservedDate` and `IsSubstituted`
- `Country.IsWorkingDay`, `NextWorkingDay`, `PreviousWorkingDay`, `AddBusinessDays`, `CountBusinessDays`
- New `HolidayObservanceRule` enum, `WeekendHelper`, and `HolidayObservanceHelper`

### Queries
- `Country.InRegion`, `InSubRegion`, `UsingCurrency`, `SpeakingLanguage`, `WithCallingCode`, `WithWeekendDay`
- `Country.Search(string, int)` — ranked across name, ISO codes, aliases, and capitals, tolerating a two-edit typo
- `Country.NearestTo(double, double, int)` — countries whose capitals are closest to a point
- `Country.GetBorderingCountries()` — neighbours as `Country` objects rather than alpha-2 codes
- `Country.DistanceTo(Country)` — great-circle kilometres between capitals

### Data Corrections
- `GetHolidays(int)` drops a fixed-date holiday when a movable rule of the same name exists. Six US
  holidays (Thanksgiving, Memorial Day, Labor Day, Columbus Day, MLK Jr. Day, Presidents' Day)
  were listed both ways and previously resolved to two different dates each.
- `HolidayType.Observance` entries are treated as commemorations, not days off, so Easter Sunday no
  longer generates a substitute Monday in the US.

### Deprecations
- `Country.IsPublicHoliday(DateTime)` is obsolete. It matched only fixed-date holidays and ignored
  the year, so movable holidays were never reported and substitute days were invisible. Use
  `IsHoliday(DateTime)`. The method still works and its behaviour is unchanged.

## Data Integrity, Catalog Status & Date-Aware Time Zones

- Distinguished 249 current ISO 3166-1 records from the formerly assigned Netherlands Antilles (`AN`) compatibility record
- Added `Country.CodeStatus`, `Country.IsCurrent`, `Country.GetCurrent()`, and `Country.GetLegacy()`
- Kept `Country.GetAll()` backward-compatible, including the `None` sentinel and legacy records
- Documented supplemental `XK` data separately from the ISO 3166-1 country catalog
- Added date-aware `CountryTimeZone.GetUtcOffset()` and `IsDaylightSavingTime()` APIs backed by host operating-system rules
- Corrected NuGet repository/project metadata and refreshed coverage claims
- Added packaged `DATA_SOURCES.md` with authoritative references, exact keyed coverage, and known limitations

## Extended Country Data, Multi-Framework Support & Test Reorganization

### Multi-Framework Support
- Added .NET 6.0, .NET 7.0, and .NET 9.0 targets alongside existing .NET 8.0, .NET Standard 2.0, and .NET Framework 4.6.2
- Now targets: `net9.0`, `net8.0`, `net7.0`, `net6.0`, `netstandard2.0`, `net462`
- FrozenDictionary optimization on .NET 8+ with automatic fallback to Dictionary on earlier frameworks

### Geographic Data (250 countries)
- Country.Population — approximate population count
- Country.AreaInSquareKilometers — total area in km²
- Country.CapitalCoordinates — latitude/longitude of the capital city (GeoCoordinate model)
- Country.BorderingCountries — ISO alpha-2 codes of neighboring countries
- Country.IsLandlocked — whether the country has no coastline

### Political Data (250 countries)
- Country.IsUnMember — whether the country is a United Nations member
- Country.IndependenceDate — date of independence (null for territories)

### Transport Data (250 countries)
- Country.DrivingSide — Left or Right (DrivingSide enum)
- Country.SpeedUnit — "km/h" or "mph"

### Electrical Systems (250 countries)
- Country.ElectricalSystem — voltage, frequency & plug types
- ElectricalSystem model with Voltage, Frequency, PlugTypes
- PlugType enum covering all international plug standards (A through O)

### Emergency Numbers (250 countries)
- Country.EmergencyNumbers — emergency telephone numbers (e.g. 911, 112, 999)

### Phone Formats (250 countries)
- Country.PhoneFormat — phone number format information
- PhoneFormat model with CallingCode, TrunkPrefix, PhoneNumberLengths

### Locale & Formatting (250 countries)
- Country.Locale — locale and formatting conventions
- CountryLocale model with DateFormat, NumberDecimalSeparator, NumberGroupSeparator, MeasurementSystem, PostalCodeFormat
- MeasurementSystem enum (Metric, Imperial, USCustomary)

### Country Translations (250 countries)
- Country.Translations — country name in 10+ languages (fr, es, de, ar, zh, ja, ru, pt, it, ko, hi)
- Country.GetNameInLanguage(string) — get country name in a specific language

### Subdivisions (50+ countries)
- Country.Subdivisions — ISO 3166-2 first-level administrative subdivisions
- Subdivision model with Code, Name, Type
- SubdivisionHelper with data for 50+ countries (states, provinces, regions, cantons, etc.)

### Movable Holidays (40+ countries)
- Country.MovableHolidays — holidays with dates that vary by year (Easter, Thanksgiving, etc.)
- MovableHoliday model with Name, GetDate(year), IsOnDate(date)
- Country.GetAllHolidaysOnDate(date) — combined check for fixed + movable holidays
- Easter computation via Computus algorithm
- NthWeekdayOfMonth, LastWeekdayOfMonth, LastWeekdayBefore helper methods

### Currency Extensions
- Currency.DecimalPlaces — minor units (0 for JPY, 2 for USD/EUR, 3 for KWD/BHD)
- Currency.GetCountriesUsingCurrency() — reverse lookup of all countries using this currency

### Language Extensions
- Language.NativeName — native name of the language (e.g. "Deutsch", "العربية", "中文")
- Language.Script — primary writing script (e.g. "Latin", "Arabic", "Cyrillic", "Han")
- Language.TextDirection — LeftToRight or RightToLeft (TextDirection enum)

### Alternative TLDs
- Country.AlternativeTlds — additional country-code TLDs (e.g. ".uk" for GB alongside ".gb")

### Test Reorganization (SRP)
- Split monolithic ExtendedFeaturesTests.cs into 13 focused test files following Single Responsibility Principle
- GeographicDataTests, PoliticalDataTests, TransportDataTests, ElectricalSystemTests, EmergencyNumberTests, PhoneFormatTests, LocaleTests, TranslationTests, SubdivisionTests, MovableHolidayTests, CurrencyExtendedTests, LanguageExtendedTests, CountryIntegrationTests
- 745 total unit tests, 0 failures, 0 warnings

### Reflection, Timezone Coverage & Country Name Aliases
- Country static-init reflection scan is now computed once and reused (was repeated 6x at startup)
- Added missing IANA time zone entries for Guernsey (GG), Jersey (JE), Isle of Man (IM), Heard & McDonald Islands (HM), and the legacy Netherlands Antilles (AN) code — time zone data now covers all 250 countries/territories, matching the README's existing claim
- Country.GetHolidayOccurrencesOnDate — combined fixed + movable holiday query that returns rich HolidayOccurrence objects (name, date, HolidayType, IsMovable) instead of bare names
- CountryHelper.NameAliases — common colloquial country names (e.g. "USA", "Russia", "South Korea", "Ivory Coast", "DR Congo") now resolve via Country.GetCountry/GetCountryOrDefault/IsValid

---

## Time Zones

- Time Zones — IANA Time Zone Database support for all 250 countries & territories
- CountryTimeZone model with IanaId, UtcOffsetHours, ObservesDst, UtcOffset, UtcOffsetString, ToString()
- TimeZoneHelper.All — complete dictionary of alpha-2 codes to time zone lists
- Country.TimeZones — IANA time zones for the country, accessed directly from the Country object
- Country.HasMultipleTimeZones — whether the country spans more than one time zone
- Country.GetPrimaryTimeZone() — capital-city / primary time zone
- Country.GetTimeZonesWithDst() — filter to DST-observing zones
- Country.GetUtcOffsets() — distinct UTC offsets across all zones
- Fractional UTC offsets supported (e.g. +5:30 India, +5:45 Nepal, -3:30 Newfoundland)
- DST flagged per zone (e.g. US Eastern = DST, Hawaii = no DST)
- Multi-zone countries: US (7), Russia (11), Canada (7), Australia (8), Brazil (8), Antarctica (10), and more

## Time Zones, Holidays, SubRegion, Demonym & TLD

- Holidays support — fixed-date public holidays for 190+ countries, accessible via Country.Holidays
- Holiday model with Name, Month, Day, Type, Date, GetDate(), IsOnDate(), ToString()
- HolidayType enum: Public, Bank, Religious, National, Observance
- HolidayHelper.All — complete dictionary of alpha-2 codes to holiday lists
- Country methods: GetHolidaysByType(), IsPublicHoliday(), GetHolidayOnDate()
- SubRegion — UN M49 sub-region for every country (e.g. Southern Asia, Western Europe)
- Demonym — what residents of each country are called (e.g. Pakistani, American)
- TLD — country-code top-level domain for every country (e.g. .pk, .us, .jp)
- 312 unit tests covering holidays, SubRegion, Demonym, TLD, and all existing APIs
- 98 additional unit tests for time zones (410 total)

## Country-Centric Architecture

- Country-centric design — Country is now the central entity carrying Currency and OfficialLanguages
- Official Languages — each country carries its official languages
- Flag emoji — Country.Flag property returns the Unicode flag emoji
- Dictionary maps — pre-built Alpha2CodeMap, Alpha3CodeMap, NumericCodeMap, NameMap for O(1) lookups
- OrDefault variants — GetCountryOrDefault(), GetCurrencyOrDefault(), GetLanguageOrDefault()
- Validation methods — IsValid() on Country, Currency, and Language
- Multi-targeting — supports net9.0, net8.0, net7.0, net6.0, netstandard2.0, and net462

## Initial Release

- 250 countries and territories — ISO 3166-1 (alpha-2, alpha-3, numeric) with capitals, regions, and E.164 calling codes
- 150+ currencies — ISO 4217 (code, numeric, symbol)
- 475+ languages — ISO 639-1 (alpha-2) and ISO 639-2 (alpha-3)
- Static helper classes — CountryHelper, CurrencyHelper, LanguageHelper with compile-time access
- Custom exceptions — CountryNotFoundException, CurrencyNotFoundException, LanguageNotFoundException
- Zero dependencies — no third-party packages required
- Immutable and thread-safe — all data is readonly singletons
