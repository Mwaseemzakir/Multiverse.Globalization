using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Multiverse.Playground.Services;

/// <summary>
/// The only type that touches Roslyn. Roslyn is lazy-loaded, so nothing outside this class may
/// mention a Roslyn type, not even in a field or a method signature: the runtime resolves those
/// when the declaring type loads, which would be before the assemblies arrive.
/// </summary>
internal static class RoslynCompiler
{
    /// <summary>Usings every snippet gets, so samples stay short.</summary>
    public const string GlobalUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.Globalization;
        global using System.Linq;
        global using System.Threading.Tasks;
        global using Multiverse.Globalization.Astronomy;
        global using Multiverse.Globalization.Banking;
        global using Multiverse.Globalization.Countries;
        global using Multiverse.Globalization.Currencies;
        global using Multiverse.Globalization.Electrical;
        global using Multiverse.Globalization.Holidays;
        global using Multiverse.Globalization.Languages;
        global using Multiverse.Globalization.Subdivisions;
        global using Multiverse.Globalization.Tax;
        global using Multiverse.Globalization.TimeZones;
        """;

    private static readonly CSharpParseOptions ParseOptions =
        new(LanguageVersion.Latest, DocumentationMode.None);

    private static readonly KeyValuePair<string, ReportDiagnostic>[] UnificationNotices =
    [
        new("CS1701", ReportDiagnostic.Suppress),
        new("CS1702", ReportDiagnostic.Suppress),
        new("CS1705", ReportDiagnostic.Suppress),
    ];

    private static int _submission;

    /// <summary>Wraps raw assembly images as metadata references. Returns them as object to keep Roslyn out of callers.</summary>
    public static object CreateReferences(IEnumerable<byte[]> images) =>
        images.Select(image => (MetadataReference)MetadataReference.CreateFromImage(image)).ToImmutableArray();

    public static CompileResult Compile(string code, object references)
    {
        var userTree = CSharpSyntaxTree.ParseText(code, ParseOptions, path: "Program.cs");
        var usingsTree = CSharpSyntaxTree.ParseText(GlobalUsings, ParseOptions, path: "GlobalUsings.cs");

        var compilation = CSharpCompilation.Create(
            $"Playground{Interlocked.Increment(ref _submission)}",
            [usingsTree, userTree],
            (ImmutableArray<MetadataReference>)references,
            new CSharpCompilationOptions(
                OutputKind.ConsoleApplication,
                optimizationLevel: OptimizationLevel.Debug,
                nullableContextOptions: NullableContextOptions.Enable,
                allowUnsafe: false,
                // WebAssembly runs on one thread; a parallel build would only add overhead.
                concurrentBuild: false,
                // The package is built against .NET 9 references and the playground against .NET 10;
                // the SDK hides these unification notices in normal builds, so do the same.
                specificDiagnosticOptions: UnificationNotices));

        using var peStream = new MemoryStream();
        var emit = compilation.Emit(peStream);

        var diagnostics = emit.Diagnostics
            .Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            // Unused usings in the injected file are noise.
            .Where(d => d.Location.SourceTree != usingsTree || d.Severity == DiagnosticSeverity.Error)
            .Select(ToDiagnostic)
            .OrderByDescending(d => d.IsError)
            .ThenBy(d => d.Line)
            .ToList();

        return new CompileResult(emit.Success ? peStream.ToArray() : null, diagnostics);
    }

    private static CodeDiagnostic ToDiagnostic(Diagnostic d)
    {
        var span = d.Location.IsInSource ? d.Location.GetLineSpan() : default;
        return new CodeDiagnostic(
            d.Id,
            d.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            d.Severity == DiagnosticSeverity.Error,
            d.Location.IsInSource ? span.StartLinePosition.Line + 1 : 0,
            d.Location.IsInSource ? span.StartLinePosition.Character + 1 : 0,
            d.Location.IsInSource ? span.EndLinePosition.Line + 1 : 0,
            d.Location.IsInSource ? span.EndLinePosition.Character + 1 : 0);
    }
}

public sealed record CompileResult(byte[]? Assembly, IReadOnlyList<CodeDiagnostic> Diagnostics);

/// <summary>A compiler message with 1-based positions, as Monaco markers expect.</summary>
public sealed record CodeDiagnostic(
    string Id, string Message, bool IsError, int Line, int Column, int EndLine, int EndColumn);
