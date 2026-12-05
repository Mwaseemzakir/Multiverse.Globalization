# Multiverse playground

The interactive half of the documentation site: a Blazor WebAssembly app that runs the Multiverse
package in the browser. It is published to
<https://mwaseemzakir.github.io/Multiverse.Globalization/playground/>, next to the DocFX docs.

| Page | Shows |
|---|---|
| Countries | Fuzzy search, region filter, and a detail page per country with everything the package knows about it |
| Validate | IBAN, VAT number, phone number and postal code validation, with the reason a value fails |
| Holidays | National and regional calendars for any year, plus a business-day calculator |
| Money | Currency formatting by locale, minor units, all ISO 4217 currencies |
| Addresses | `AddressForm` rules, validation and envelope formatting |
| Languages | ISO 639 languages, scripts, text direction and where each is official |
| Run C# | Roslyn compiling and running your code against the package, in the page |

Each page ends with the C# that produces what it shows, and a link that opens that code in Run C#.

## Run it locally

Needs the .NET 10 SDK.

```bash
dotnet watch --project samples/Multiverse.Playground
```

The project references `Multiverse/Multiverse.Globalization.csproj`, so changes to the package show up on the next build.
It is deliberately not in `Multiverse.sln`: the NuGet workflow builds that solution with the .NET 8 SDK.

## How Run C# works

- **Compiler.** `Microsoft.CodeAnalysis.CSharp` is lazy-loaded (`BlazorWebAssemblyLazyLoad`) when the page opens, so the other pages don't download it.
- **References.** Roslyn needs metadata, which the runtime's webcil assemblies don't carry. At build time the
  `StagePlaygroundReferences` target copies the targeting-pack reference assemblies listed in
  `PlaygroundFrameworkReference`, plus the Multiverse assembly, to `wwwroot/refs/*.bin` (git-ignored) and lists them in `refs/index.txt`.
  To make another framework assembly usable from the playground, add it there.
- **Trimming.** The package, `System.Private.CoreLib`, LINQ, collections, console and regex are rooted so code typed
  into the page finds every member. Something outside those can still be trimmed away; the page then explains the
  `MissingMethodException` instead of failing silently.
- **Running.** The emitted assembly is loaded with `Assembly.Load` and its entry point invoked with `Console.Out`
  redirected. WebAssembly is single-threaded, so an endless loop freezes the tab.
- **Editor.** Monaco loads from jsDelivr. If it can't, the page falls back to a plain textarea.
- **Sharing.** Code travels in the URL fragment as base64url, which never reaches a server.

## Deployment

`.github/workflows/docs.yml` builds DocFX, publishes this project, copies it to `_site/playground/`, rewrites
`<base href>` to `/<repository>/playground/`, and copies its `index.html` to the site's `404.html`. That
copy is what makes deep links such as `/playground/countries/JP` work on GitHub Pages; for any URL outside the
playground, `js/interop.js` shows a "not found" message instead of starting the app.
