namespace Multiverse.Playground;

/// <summary>Links out of the playground to the rest of the project.</summary>
public static class SiteLinks
{
    public const string Docs = "https://mwaseemzakir.github.io/Multiverse.Globalization/";
    public const string Guide = Docs + "guide/README.html";
    public const string Api = Docs + "api/Multiverse.Globalization.html";
    public const string GitHub = "https://github.com/Mwaseemzakir/Multiverse.Globalization";
    public const string NuGet = "https://www.nuget.org/packages/Multiverse";

    /// <summary>The DocFX page for a public type, e.g. <c>ApiFor(typeof(Country))</c>.</summary>
    public static string ApiFor(Type type) => Docs + "api/" + type.FullName + ".html";
}
