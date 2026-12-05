using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components.WebAssembly.Services;

namespace Multiverse.Playground.Services;

/// <summary>
/// Compiles and runs playground code in the browser: lazy-loads Roslyn, fetches the reference
/// assemblies staged under refs/, then emits each snippet to memory and invokes its entry point
/// with console output captured.
/// </summary>
public sealed class CodeRunner(HttpClient http, LazyAssemblyLoader lazyLoader)
{
    private static readonly string[] CompilerAssemblies =
    [
        // Must match the BlazorWebAssemblyLazyLoad items in the project file.
        "System.Reflection.Metadata.wasm",
        "System.Text.Encoding.CodePages.wasm",
        "System.Private.Xml.wasm",
        "Microsoft.CodeAnalysis.wasm",
        "Microsoft.CodeAnalysis.CSharp.wasm",
    ];

    // Typed as object so this class never mentions a Roslyn type; see RoslynCompiler.
    private object? _references;
    private Task? _loading;

    public bool IsReady => _references is not null;

    /// <summary>Loads the compiler and references once; later calls share the same work.</summary>
    public Task EnsureReadyAsync() => _loading ??= LoadAsync();

    private async Task LoadAsync()
    {
        var loadCompiler = lazyLoader.LoadAssembliesAsync(CompilerAssemblies);

        var index = await http.GetStringAsync("refs/index.txt");
        var names = index.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var images = await Task.WhenAll(names.Select(name => http.GetByteArrayAsync("refs/" + name)));

        await loadCompiler;
        _references = CreateReferences(images);
    }

    // Kept out of the async method so its body is only compiled after Roslyn has loaded.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object CreateReferences(byte[][] images) => RoslynCompiler.CreateReferences(images);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static CompileResult CompileCore(string code, object references) => RoslynCompiler.Compile(code, references);

    public async Task<RunResult> RunAsync(string code)
    {
        await EnsureReadyAsync();

        var compileWatch = Stopwatch.StartNew();
        var compiled = CompileCore(code, _references!);
        compileWatch.Stop();

        if (compiled.Assembly is null)
            return new RunResult(false, "", compiled.Diagnostics, null, compileWatch.Elapsed, TimeSpan.Zero);

        var output = new StringWriter();
        var originalOut = Console.Out;
        var originalError = Console.Error;
        Console.SetOut(output);
        Console.SetError(output);

        var runWatch = Stopwatch.StartNew();
        string? exception = null;
        try
        {
            var assembly = Assembly.Load(compiled.Assembly);
            var entry = assembly.EntryPoint ?? throw new InvalidOperationException("The code has no entry point. Write top-level statements or a static Main method.");
            var args = entry.GetParameters().Length == 1 ? new object[] { Array.Empty<string>() } : null;

            var result = entry.Invoke(null, args);
            if (result is Task task)
                await task;
        }
        catch (Exception ex)
        {
            var actual = ex is TargetInvocationException { InnerException: { } inner } ? inner : ex;
            exception = $"{actual.GetType().FullName}: {actual.Message}";
            if (actual is MissingMemberException or TypeLoadException)
                exception += "\nThis part of .NET was trimmed out of the browser build to keep the download small. It works in a normal app.";
        }
        finally
        {
            runWatch.Stop();
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        return new RunResult(exception is null, output.ToString(), compiled.Diagnostics, exception, compileWatch.Elapsed, runWatch.Elapsed);
    }
}

public sealed record RunResult(
    bool Succeeded,
    string Output,
    IReadOnlyList<CodeDiagnostic> Diagnostics,
    string? Exception,
    TimeSpan CompileTime,
    TimeSpan RunTime)
{
    public bool Compiled => !Diagnostics.Any(d => d.IsError);
}
