using System.Text;

namespace Multiverse.Playground.Services;

/// <summary>
/// Carries playground code in a URL fragment as base64url UTF-8, so a snippet can be shared as a
/// link. The fragment never reaches a server.
/// </summary>
public static class SnippetLink
{
    public static string Encode(string code) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(code))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static bool TryDecode(string? fragment, out string code)
    {
        code = "";
        if (string.IsNullOrWhiteSpace(fragment))
            return false;

        var s = fragment.TrimStart('#').Replace('-', '+').Replace('_', '/');
        s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');

        try
        {
            code = Encoding.UTF8.GetString(Convert.FromBase64String(s));
            return code.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
