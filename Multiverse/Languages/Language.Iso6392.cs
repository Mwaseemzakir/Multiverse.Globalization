namespace Multiverse.Globalization.Languages;

/// <summary>
/// ISO 639-2 bibliographic (B) and terminology (T) codes. Twenty languages have two alpha-3
/// codes — German is "ger" (B) and "deu" (T) — and lookups accept either form.
/// </summary>
public sealed partial class Language
{
    /// <summary>The 20 ISO 639-2 languages whose bibliographic and terminology codes differ.</summary>
    private static readonly (string Bibliographic, string Terminology)[] BibliographicTerminologyPairs =
    [
        ("alb", "sqi"), ("arm", "hye"), ("baq", "eus"), ("bur", "mya"), ("chi", "zho"),
        ("cze", "ces"), ("dut", "nld"), ("fre", "fra"), ("geo", "kat"), ("ger", "deu"),
        ("gre", "ell"), ("ice", "isl"), ("mac", "mkd"), ("mao", "mri"), ("may", "msa"),
        ("per", "fas"), ("rum", "ron"), ("slo", "slk"), ("tib", "bod"), ("wel", "cym"),
    ];

    /// <summary>Maps each B code to its T code and each T code to its B code.</summary>
    private static readonly Dictionary<string, string> AlternateAlpha3 = BuildAlternateAlpha3();

    /// <summary>
    /// ISO 639-2/B (bibliographic) code, e.g. "ger" for German. Identical to
    /// <see cref="Alpha3TerminologyCode"/> for all but 20 languages.
    /// </summary>
    public string Alpha3BibliographicCode => FindPair(Alpha3Code) is { } pair ? pair.Bibliographic : Alpha3Code;

    /// <summary>
    /// ISO 639-2/T (terminology) code, e.g. "deu" for German — the form used by ISO 639-3,
    /// BCP 47 and most modern systems. Identical to <see cref="Alpha3BibliographicCode"/> for
    /// all but 20 languages.
    /// </summary>
    public string Alpha3TerminologyCode => FindPair(Alpha3Code) is { } pair ? pair.Terminology : Alpha3Code;

    /// <summary>Resolves an alpha-3 code in whichever form the catalog does not store.</summary>
    private static Language? FindByAlternateAlpha3(string lowerIdentifier)
        => AlternateAlpha3.TryGetValue(lowerIdentifier, out var stored)
           && LanguageHelper.Alpha3CodeMap.TryGetValue(stored, out var language)
            ? language
            : null;

    private static (string Bibliographic, string Terminology)? FindPair(string alpha3)
    {
        foreach (var pair in BibliographicTerminologyPairs)
            if (string.Equals(pair.Bibliographic, alpha3, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(pair.Terminology, alpha3, StringComparison.OrdinalIgnoreCase))
                return pair;

        return null;
    }

    private static Dictionary<string, string> BuildAlternateAlpha3()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (b, t) in BibliographicTerminologyPairs)
        {
            map[b] = t;
            map[t] = b;
        }

        return map;
    }
}
