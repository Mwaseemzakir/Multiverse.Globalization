# Data sources and coverage

Multiverse is an offline, hand-maintained reference-data library. Code and data are reviewed
against authoritative or primary sources where practical, but the current dataset does not yet
retain row-level provenance or an independently verified “accurate as of” date. Consumers should
therefore treat changing values such as population, holiday observance, UTC offsets, political
status, and phone numbering rules as reference data rather than real-time authority.

## Reference sources

| Dataset | Primary reference |
|---|---|
| Country/area names, numeric codes and regions | [United Nations M49](https://unstats.un.org/unsd/methodology/m49/) |
| ISO alpha codes and assignment status | [ISO 3166](https://www.iso.org/iso-3166-country-codes.html) |
| Time-zone identifiers and rules | [IANA Time Zone Database](https://www.iana.org/time-zones) |
| International calling and numbering information | [ITU-T E.164](https://www.itu.int/rec/T-REC-E.164/) |
| Locale conventions and translated territory names | [Unicode CLDR](https://cldr.unicode.org/) |
| IBAN lengths and BBAN structures | [SWIFT IBAN Registry](https://www.swift.com/standards/data-standards/iban-international-bank-account-number) (ISO 13616) |
| EU VAT-number formats | [European Commission VIES](https://ec.europa.eu/taxation_customs/vies/) |
| Islamic holiday dates | Umm al-Qura calendar (`System.Globalization.UmAlQuraCalendar`) |
| Chinese/Korean lunisolar dates | `System.Globalization.ChineseLunisolarCalendar`, `KoreanLunisolarCalendar` |

These links identify the standards used for review; they do not imply endorsement. Source
licenses and terms must be checked before importing or redistributing source datasets verbatim.

## Catalog scope

- 249 current ISO 3166-1 country/area records.
- 1 formerly assigned compatibility record: Netherlands Antilles (`AN`/`ANT`).
- `Country.GetAll()` also includes the `CountryHelper.None` sentinel for backward compatibility.
- `XK` is a widely used user-assigned code for Kosovo. It is supplemental data in selected maps
  (time zones, locales, and translations), not an ISO 3166-1 `Country` record.

## Current keyed coverage

| Dataset | Codes with explicit records |
|---|---:|
| Fixed-date holidays | 213 |
| Movable holidays | 109 |
| Regional (subdivision) holidays | 41 subdivisions (16 DE, 9 CA, 14 US incl. DC, 2 AU) |
| Regional exclusions of national holidays | 4 subdivisions (AU-WA, AU-QLD, CH-TI, CH-VS) |
| IBAN formats | 87 prefixes, including `XK` |
| VAT-number formats | 31 prefixes (EU-27, `XI`, `GB`, `CH`, `NO`) |
| Address-form rules | 17 explicit; all others derived from locale and subdivision data |
| Time zones | 251, including supplemental `XK` |
| Electrical systems | 247 |
| Emergency numbers | 250 |
| Phone formats | 233 |
| Locales | 251, including supplemental `XK` |
| Country-name translations | 251, including supplemental `XK` |
| First-level subdivisions | 59 |
| Weekend deviations | 22 (all other countries default to Saturday–Sunday) |
| Substitute-day rules | 13 (all other countries observe holidays on their calendar date) |

Missing data is returned as an empty collection or `null`, depending on the API. A missing record
must not be interpreted as proof that a country has no holidays, phone service, subdivisions, or
electrical system.

## Time-zone accuracy

`CountryTimeZone.UtcOffset` and `ObservesDst` are bundled standard-offset/support snapshots. They
are not a replacement for IANA transition rules. Use `GetUtcOffset(instant)` and
`IsDaylightSavingTime(instant)` for date-aware results; those methods resolve the time-zone rules
installed on the host operating system.

## Weekends

`Country.WeekendDays` defaults to Saturday–Sunday and stores only the countries that deviate, in
`WeekendHelper.Exceptions`. Coverage is the well-established national conventions: the
Friday–Saturday weekend across much of the Middle East and North Africa, Friday-only in Iran,
Saturday-only in Nepal, and Brunei's split Friday-and-Sunday weekend.

Known limitations:

- The UAE moved to a Saturday–Sunday weekend in January 2022 and therefore carries no exception
  entry. Countries that change their working week will lag until the dataset is refreshed.
- Sub-national variation is not modelled. Four Malaysian states keep a Friday–Saturday weekend
  while the federal weekend is Saturday–Sunday, and India's public sector observes a Sunday-only
  weekend against a private-sector norm of Saturday–Sunday. Both take the national default.
- Half-days (Friday in the UAE, Saturday in Hong Kong) are not represented; a day is either a
  working day or it is not.

## Substitute days

`Country.ObservanceRule` records how a country moves a public holiday that lands on a weekend, and
defaults to `None`. `NearestWorkingDay` (Saturday back to Friday, Sunday forward to Monday) is the
US federal rule; `NextWorkingDay` covers the "bank holiday in lieu" convention in the UK, Ireland,
Australia, New Zealand, Canada, Japan, Singapore, Hong Kong, Malaysia, South Africa, Kenya, and
Nigeria.

Known limitations:

- The rule is applied uniformly to every holiday in a country. Real substitution law is often
  per-holiday — not every US federal holiday shifts identically at state level.
- Ad-hoc bridge days and one-off government proclamations (common in the Philippines, Indonesia,
  and India) are not modelled.
- `HolidayType.Observance` entries are treated as commemorations rather than days off, so they
  neither shift nor count against working-day arithmetic.

## Islamic and lunisolar holidays

Islamic holidays are computed with the Umm al-Qura calendar for 1901–2076 and the tabular Hijri
calendar outside that range, and are flagged `IsEstimated`. Umm al-Qura dates match Saudi
announcements; countries that begin months on a local moon sighting — Pakistan, Bangladesh,
India, Morocco, Nigeria and others — frequently observe a day later, and the official date is
confirmed only days ahead. Where the number of Eid days is set by annual decree, only the days
fixed in law or consistently granted are listed.

East Asian holidays use the Chinese lunisolar calendar (1901–2100), the Korean lunisolar calendar
for Korea (to 2050, Chinese thereafter), and a solar-term approximation for Qingming (2001–2099).
Vietnam's calendar is reckoned on UTC+7, so its Tết entries are flagged estimated.

Known limitations:

- Thai, Burmese, Lao, Cambodian, and Mongolian calendars are not modelled (see below for the
  Hindu calendar and Sri Lankan Poya days).
- China's annually announced make-up working days (调休) are not represented.
- Hong Kong's rule granting a fourth Lunar New Year day when one of the three falls on a Sunday is
  not modelled.

## Hindu and Buddhist holidays

There is no Hindu calendar in .NET, so Multiverse computes one: Sun and Moon positions after
Meeus (*Astronomical Algorithms*, chapters 25 and 47 — full moons match published times to the
minute), lunar days (tithis) of 12° of elongation, months named by the Sun's sidereal sign with
the Lahiri ayanamsa, and intercalary (adhika) months where no solar ingress occurs.

A festival is the day its tithi is in effect at the time tradition prescribes, at a reference
location:

| Holiday | Tithi | Rule | Place |
|---|---|---|---|
| Diwali (India) | Ashvin Amavasya | in effect at dusk (pradosh) | New Delhi |
| Holi (India) | Phalguna Purnima + 1 day | the Holika bonfire evening after Bhadra | New Delhi |
| Dussehra (India) | Ashvin Shukla Dashami | in effect in the afternoon (aparahna); Shravana nakshatra | New Delhi |
| Buddha Purnima (India) | Vaishakha Purnima | in effect at sunrise | New Delhi |
| Deepavali (Singapore, Malaysia, Sri Lanka) | Ashvin Krishna Chaturdashi | in effect at dawn (Tamil reckoning) | Chennai / Colombo |
| Poya days (Sri Lanka) | every Purnima | the evening that holds the full moon | Colombo |
| Vesak (Singapore) | 15th day of the 4th Chinese lunar month | — | — |

Validation against published holiday lists (officeholidays.com — India and Singapore 2015–2027,
Sri Lanka 2023–2027; the official CBSL and MOM sites refused automated access):

| Holiday | Matched by rule | Pinned to the published date |
|---|---|---|
| Diwali, Buddha Purnima | 13 of 13 years each | — |
| Holi | 11 of 13 | 2022, 2027 (both a day later in several states) |
| Dussehra | 12 of 13 | 2026 (21 October in nine states) |
| Tamil Deepavali | 18 of 18 | — |
| Singapore Vesak | 13 of 13 | — |
| Sri Lanka Poya | 55 of 61 | 6 dates, all one day later than computed |

Sri Lanka's almanac is reckoned traditionally and can place a Poya up to a day from the
astronomical rule; it also placed its extra (Adhi) Poya differently from the Indian intercalary
month in 2023 and 2026, and those names are pinned. Every rule is flagged `IsEstimated`:
published years are exact, later years are predictions.

Indian states frequently observe these festivals on a neighbouring day; the dates here are the
Central Government / most widely observed date. Nepal (Bikram Sambat), Bangladesh, Indonesia
(Waisak) and Malaysia (Wesak) set their own dates and are not yet covered.

## Regional holidays

`Country.GetHolidayCalendar(subdivisionCode)` adds subdivision holidays to the national calendar.
Coverage is all 16 German states, nine Canadian provinces, well-known US state holidays in 13
states plus DC, and Australia's state-specific King's Birthday. A subdivision calendar can also
drop national holidays the subdivision does not observe: Good Friday in Ticino and Valais, Easter
and Whit Monday in Valais, and the June King's Birthday in Western Australia and Queensland.
The national calendar lists what most of the country observes.

Western Australia's King's Birthday is proclaimed annually; it is modelled as the last Monday in
September (with the 2024 exception, 23 September) and flagged `IsEstimated`. US entries are state-government closures, not obligations on private employers.
Holidays observed only in some municipalities (Assumption Day in Catholic Bavarian communities,
Corpus Christi in parts of Saxony and Thuringia) are omitted.

## Banking and tax identifiers

IBAN validation checks country, length, BBAN layout, and mod-97 check digits. VAT validation is a
format check only — neither proves an account or registration exists. Spanish, Irish, and other
VAT formats with optional letters are matched by pattern, without national checksum algorithms.

## Holiday name collisions

Several countries list the same holiday both as a fixed date — a snapshot of one particular year —
and as a movable rule. `Country.GetHolidays(int)` resolves this by dropping the fixed entry when a
movable holiday of the same name exists, since the rule reproduces the correct date in any year.
The raw `Country.Holidays` and `Country.MovableHolidays` collections are unaffected.

Future data imports should record, at minimum, source URL, source version, retrieval date,
effective date, transformation version, and per-record review status.
