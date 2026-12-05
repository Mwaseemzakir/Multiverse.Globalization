using System.Collections.ObjectModel;
using System.Text;

namespace Multiverse.Globalization.Internal;

/// <summary>
/// Read-only views over the library's static data. Every catalog is shared process-wide, so
/// handing out a <see cref="List{T}"/>, array, or <see cref="Dictionary{TKey,TValue}"/> typed
/// as a read-only interface would still let any caller cast it back and rewrite the data every
/// other caller sees — holidays, weekends, emergency numbers, translations.
/// </summary>
internal static class ReadOnly
{
    internal static IReadOnlyList<T> List<T>(T[] items) => Array.AsReadOnly(items);

    internal static IReadOnlyDictionary<TKey, TValue> Dictionary<TKey, TValue>(IDictionary<TKey, TValue> source)
        where TKey : notnull
        => new ReadOnlyDictionary<TKey, TValue>(source);

    /// <summary>A read-only snapshot of a dictionary of lists, keeping its key comparer.</summary>
    internal static IReadOnlyDictionary<string, IReadOnlyList<T>> OfLists<T>(Dictionary<string, List<T>> source)
        => new ReadOnlyDictionary<string, IReadOnlyList<T>>(
            source.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<T>)kv.Value.AsReadOnly(), source.Comparer));

    /// <summary>A read-only snapshot of a dictionary of dictionaries, keeping both key comparers.</summary>
    internal static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> OfDictionaries(
        Dictionary<string, Dictionary<string, string>> source)
        => new ReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>(
            source.ToDictionary(kv => kv.Key, kv => Dictionary<string, string>(kv.Value), source.Comparer));

    /// <summary>A read-only snapshot of a dictionary of sets, keeping its key comparer.</summary>
    internal static IReadOnlyDictionary<string, IReadOnlyCollection<string>> OfSets(Dictionary<string, HashSet<string>> source)
        => new ReadOnlyDictionary<string, IReadOnlyCollection<string>>(
            source.ToDictionary(kv => kv.Key, kv => (IReadOnlyCollection<string>)kv.Value.ToList().AsReadOnly(), source.Comparer));
}

/// <summary>Limits on caller-supplied text.</summary>
internal static class InputText
{
    private const int MaxEchoLength = 40;

    /// <summary>
    /// Renders untrusted input for an exception message. Exception messages travel into logs and,
    /// through ASP.NET Core's input formatters, into 400 responses, so the text is shortened and
    /// line breaks and other control or formatting characters are replaced — a caller cannot use
    /// it to forge log lines or reflect a megabyte of payload back to the client.
    /// </summary>
    internal static string ForMessage(string? value)
    {
        if (value is null)
            return "(null)";

        var length = Math.Min(value.Length, MaxEchoLength);
        var builder = new StringBuilder(length + 1);

        for (var i = 0; i < length; i++)
        {
            var c = value[i];
            var category = char.GetUnicodeCategory(c);

            builder.Append(char.IsControl(c) ||
                           category == System.Globalization.UnicodeCategory.Format ||
                           category == System.Globalization.UnicodeCategory.LineSeparator ||
                           category == System.Globalization.UnicodeCategory.ParagraphSeparator ||
                           char.IsSurrogate(c)
                ? '?'
                : c);
        }

        if (value.Length > MaxEchoLength)
            builder.Append('…');

        return builder.ToString();
    }

    /// <summary>Whether every character is printable ASCII.</summary>
    internal static bool IsAscii(string value)
    {
        foreach (var c in value)
            if (c > '\x7E')
                return false;

        return true;
    }
}
