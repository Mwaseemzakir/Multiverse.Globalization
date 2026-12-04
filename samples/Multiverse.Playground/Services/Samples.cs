namespace Multiverse.Playground.Services;

/// <summary>Starter programs for the C# playground. Each one compiles against the real package.</summary>
public static class Samples
{
    public sealed record Sample(string Id, string Title, string Code);

    public static IReadOnlyList<Sample> All { get; } =
    [
        new("hello", "Hello, Multiverse", """
            // Usings for System, LINQ and every Multiverse namespace are already in scope.
            var country = Country.GetCountry("Pakistan");   // a name, "PK", "PAK" or "586" all work

            Console.WriteLine($"{country.Flag} {country.Name} ({country.Alpha2Code} / {country.Alpha3Code})");
            Console.WriteLine($"Capital:    {country.Capital}");
            Console.WriteLine($"Region:     {country.Region}, {country.SubRegion}");
            Console.WriteLine($"Population: {country.Population:N0}");
            Console.WriteLine($"Currency:   {country.Currency}");
            Console.WriteLine($"Languages:  {string.Join(", ", country.OfficialLanguages.Select(l => l.Name))}");
            Console.WriteLine($"Calling:    {country.CallingCode}");
            Console.WriteLine($"Time zone:  {country.GetPrimaryTimeZone()}");
            Console.WriteLine($"Driving:    {country.DrivingSide} side");
            Console.WriteLine($"Weekend:    {string.Join(" + ", country.WeekendDays)}");
            Console.WriteLine($"In French:  {country.GetNameInLanguage("fr")}");
            """),

        new("search", "Fuzzy country search", """
            // Search tolerates typos, aliases and capitals, best match first.
            foreach (var term in new[] { "germny", "USA", "Tokyo", "kingdom", "376" })
            {
                var hits = Country.Search(term, maxResults: 3);
                Console.WriteLine($"{term,-10} → {string.Join(", ", hits.Select(c => c.Flag + " " + c.Name))}");
            }

            // Parse-style lookups for user input.
            Console.WriteLine();
            Console.WriteLine(Country.IsValid("XK") ? "XK is known" : "XK is not an ISO code here");
            Console.WriteLine(Country.GetCountryOrDefault("Narnia")?.Name ?? "Narnia: not found");
            """),

        new("holidays", "Holidays and business days", """
            var uk = Country.GetCountry("GB");
            var year = DateTime.Today.Year;

            Console.WriteLine($"Public holidays in {uk.Name}, {year}:");
            foreach (var h in uk.GetHolidays(year))
            {
                var note = h.IsSubstituted ? $"  (observed {h.ObservedDate:ddd d MMM})" : "";
                Console.WriteLine($"  {h.Date:ddd d MMM}  {h.Name}{note}");
            }

            // Business-day arithmetic skips weekends and holidays.
            var christmasEve = new DateTime(year, 12, 24);
            Console.WriteLine();
            Console.WriteLine($"3 business days after {christmasEve:d MMM}: {uk.AddBusinessDays(christmasEve, 3):ddd d MMM}");
            Console.WriteLine($"Working days in December: {uk.CountBusinessDays(new DateTime(year, 12, 1), new DateTime(year, 12, 31))}");

            // Regional calendars add their own days, such as Patriots' Day in Massachusetts.
            var massachusetts = Country.GetCountry("US").GetHolidayCalendar("MA");
            Console.WriteLine();
            foreach (var h in massachusetts.GetHolidays(year).Where(h => h.IsRegional))
                Console.WriteLine($"Massachusetts only: {h.Date:ddd d MMM}  {h.Name}");
            """),

        new("lunar", "Eid, Lunar New Year and the moon", """
            var year = DateTime.Today.Year;

            // Islamic dates are converted from the Hijri calendar; a Gregorian year can hold two.
            foreach (var d in MovableHoliday.FromHijri(year, 10, 1))
                Console.WriteLine($"Eid al-Fitr (1 Shawwal):     {d:ddd d MMM yyyy}");
            foreach (var d in MovableHoliday.FromHijri(year, 12, 10))
                Console.WriteLine($"Eid al-Adha (10 Dhu al-Hijjah): {d:ddd d MMM yyyy}");

            Console.WriteLine($"Lunar New Year (China):      {MovableHoliday.FromChineseLunar(year, 1, 1):ddd d MMM yyyy}");
            Console.WriteLine($"Seollal (Korea):             {MovableHoliday.FromKoreanLunar(year, 1, 1):ddd d MMM yyyy}");
            Console.WriteLine($"Easter Sunday:               {MovableHoliday.ComputeEasterSunday(year):ddd d MMM yyyy}");

            // Astronomical calculations, no tables.
            Console.WriteLine();
            Console.WriteLine($"Next new moon:  {LunarPhases.NextNewMoon(DateTime.UtcNow):yyyy-MM-dd HH:mm} UTC");
            Console.WriteLine($"Next full moon: {LunarPhases.NextFullMoon(DateTime.UtcNow):yyyy-MM-dd HH:mm} UTC");
            Console.WriteLine($"Today's tithi:  {HinduCalendar.GetTithi(DateTime.UtcNow)} of 30");
            """),

        new("validate", "IBAN, VAT and postal codes", """
            foreach (var input in new[] { "GB29 NWBK 6016 1331 9268 19", "DE89370400440532013000", "GB29NWBK60161331926818" })
            {
                if (Iban.TryParse(input, out var iban))
                    Console.WriteLine($"✓ {iban!.ToPrintFormat()}  {iban.Country?.Name}, BBAN {iban.Bban}");
                else
                    Console.WriteLine($"✗ {input}  {Iban.Validate(input)}");
            }

            Console.WriteLine();
            foreach (var input in new[] { "DE123456789", "FR40303265045", "GB123" })
            {
                Console.WriteLine(VatNumber.TryParse(input, out var vat)
                    ? $"✓ {vat}  {vat!.Country.Name}{(vat.IsEu ? ", EU" : "")}"
                    : $"✗ {input}");
            }

            Console.WriteLine();
            var postcodes = new (string Country, string Code)[] { ("US", "90210"), ("GB", "SW1A 1AA"), ("CA", "K1A 0B1"), ("DE", "1234") };
            foreach (var (code, postal) in postcodes)
                Console.WriteLine($"{code} {postal,-9} {(Country.GetCountry(code).Locale!.IsValidPostalCode(postal) ? "valid" : "invalid")}");
            """),

        new("phones", "Phone numbers", """
            var pk = Country.GetCountry("PK");

            // Accepts national, international and E.164 forms with any punctuation.
            foreach (var input in new[] { "0300-1234567", "+92 300 1234567", "923001234567", "12345" })
            {
                if (pk.TryParsePhoneNumber(input, out var number))
                    Console.WriteLine($"{input,-18} → E.164 {number!.ToE164()}, national {number.ToNational()}");
                else
                    Console.WriteLine($"{input,-18} → not a valid {pk.Name} number");
            }

            // Who uses +1?
            Console.WriteLine();
            Console.WriteLine("+1: " + string.Join(", ", Country.WithCallingCode("+1").Select(c => c.Alpha2Code)));
            """),

        new("money", "Money formatting", """
            var amount = 1234567.891m;

            // The same amount in each country's own currency and separators.
            foreach (var code in new[] { "US", "DE", "FR", "CH", "IN", "JP", "KW", "BR" })
            {
                var country = Country.GetCountry(code);
                var currency = country.Currency!;
                var position = code is "US" or "IN" or "JP" or "GB" ? CurrencySymbolPosition.Prefix : CurrencySymbolPosition.Suffix;
                Console.WriteLine($"{country.Flag} {currency.Code}  {currency.Format(amount, country.Locale, position),-20} ({currency.DecimalPlaces} decimals, {currency.ToMinorUnits(amount):N0} minor units)");
            }

            Console.WriteLine();
            Console.WriteLine("Euro countries: " + string.Join(" ", Country.UsingCurrency("EUR").Select(c => c.Flag)));
            """),

        new("address", "Address forms", """
            foreach (var code in new[] { "US", "GB", "JP", "AE" })
            {
                var form = Country.GetCountry(code).AddressForm;
                Console.WriteLine($"{code}: {form.StateLabel}{(form.RequiresState ? " (required)" : "")}, " +
                                  $"{(form.HasPostalCodes ? form.PostalCodeLabel + (form.RequiresPostalCode ? " (required)" : "") : "no postal codes")}");
            }

            Console.WriteLine();
            var us = Country.GetCountry("US");
            foreach (var error in us.AddressForm.Validate("1600 Amphitheatre Pkwy", "Mountain View", "Narnia", "9404"))
                Console.WriteLine($"✗ {error}");

            Console.WriteLine();
            Console.WriteLine(us.Locale!.FormatAddress("1600 Amphitheatre Pkwy", "Mountain View", "CA", "94043", "United States"));
            """),

        new("linq", "Query the catalog with LINQ", """
            var countries = Country.GetCurrent();

            Console.WriteLine("Most populous:");
            foreach (var c in countries.OrderByDescending(c => c.Population).Take(5))
                Console.WriteLine($"  {c.Flag} {c.Name,-28} {c.Population,15:N0}");

            Console.WriteLine();
            Console.WriteLine($"Drive on the left: {countries.Count(c => c.DrivingSide == DrivingSide.Left)} of {countries.Count}");
            Console.WriteLine($"Landlocked:        {countries.Count(c => c.IsLandlocked)}");
            Console.WriteLine($"Friday weekend:    {string.Join(" ", Country.WithWeekendDay(DayOfWeek.Friday).Select(c => c.Flag))}");

            Console.WriteLine();
            Console.WriteLine("Most time zones:");
            foreach (var c in countries.OrderByDescending(c => c.TimeZones.Count).Take(3))
                Console.WriteLine($"  {c.Name}: {c.TimeZones.Count}");

            var paris = Country.GetCountry("FR");
            Console.WriteLine();
            Console.WriteLine($"Paris → Berlin: {paris.DistanceTo(Country.GetCountry("DE")):N0} km");
            Console.WriteLine($"Nearest to (35.68, 139.65): {string.Join(", ", Country.NearestTo(35.68, 139.65, count: 3).Select(c => c.Name))}");
            """),

        new("timezones", "Time zones around the world", """
            var now = DateTimeOffset.UtcNow;

            foreach (var code in new[] { "US", "IN", "NP", "AU", "BR" })
            {
                var country = Country.GetCountry(code);
                Console.WriteLine($"{country.Flag} {country.Name}: {country.TimeZones.Count} zone(s)");

                foreach (var tz in country.TimeZones.Take(3))
                {
                    var local = tz.TryGetSystemTimeZone(out var info)
                        ? TimeZoneInfo.ConvertTime(now, info!).ToString("HH:mm")
                        : "n/a";
                    Console.WriteLine($"    {tz.IanaId,-26} {tz.UtcOffsetString}{(tz.ObservesDst ? " DST" : "    ")}  now {local}");
                }
            }
            """),
    ];

    public static Sample Default => All[0];
}
