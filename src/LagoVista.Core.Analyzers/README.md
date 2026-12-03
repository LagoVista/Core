# LagoVista.Core.Analyzers

Central, compile-time-only Roslyn analyzers for LagoVista engineering conventions. The analyzer targets netstandard2.0 and ships as a separate assembly. Neither Core nor its runtime libraries reference this project or Roslyn.

## Distribution

Forge discovers the sibling Package.nuspec using the existing Core dotnet-nuget build target. The package contains the analyzer DLL under `analyzers/dotnet/cs`, not `lib` or `runtimes`, and declares no Roslyn dependencies. Core's existing packages are intentionally unchanged in this initial release. When broad adoption is approved, design and test transitive distribution through Core separately; do not assume normal NuGet analyzer assets flow transitively.

All implemented diagnostics must have `isEnabledByDefault: false`, a stable LV identifier and no NotConfigurable tag. Projects can explicitly enable individual rules through .editorconfig. For example:

```ini
[*.cs]
dotnet_diagnostic.LV0002.severity = none
# Change to suggestion, warning, or error when ready.
```

## Rule registry

| ID | Convention | State |
| --- | --- | --- |
| LV0001 | Configuration participates in standard discovery | Reserved; define discovery contract before implementation |
| LV0002 | Newtonsoft.Json for owned serialization | Implemented; disabled by default; semantic symbol checks for System.Text.Json and System.Net.Http.Json |
| LV0003 | Standard notification service registration | Reserved |
| LV0004 | Standard REST controller return contracts | Reserved |
| LV0005 | Organizational scoping where applicable | Reserved |

LV0002 does not analyze generated code. Document justified interoperability exceptions using ordinary Roslyn diagnostic suppression. Existing repository-specific analyzers are not replaced by this initial package.

Add positive, negative, default-disabled, explicit-enablement and suppression tests for each new rule. Do not reserve a rule by shipping a no-op analyzer. Keep rule IDs stable and update the analyzer release tracking files when a rule ships.

## Verification

Build the root Core.sln and run the analyzer test project. Inspect the generated LagoVista.Core.Analyzers nupkg to verify the analyzer path and absence of lib/runtime assets and Roslyn dependencies. Stable publication follows the standard Forge Core package-set process.
