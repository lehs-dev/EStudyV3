---
name: writing-dotnet-apps
description: Write idiomatic .NET 10 and C# 14 code. Use for SDK setup, project configuration, language features, package APIs, dependency injection, and general C# implementation.
---


# Writing .NET applications

## Discover exact versions

1. Inspect `global.json` (SDK and runner), project files and inherited MSBuild settings, central packages, lock files, `.config/dotnet-tools.json`, CI and neighboring implementations.
2. Run `dotnet --info` and `dotnet --list-sdks` if available. Optional read-only helper: `python .agents/skills/writing-dotnet-apps/scripts/inspect-dotnet.py .`. It inventories declared and restored versions, not evaluated MSBuild. Confirm conditional properties with `dotnet msbuild <project> -getProperty:TargetFramework,LangVersion,Nullable` where supported.
3. Inspect `obj/project.assets.json` for resolved packages (may be stale); restore only when permitted. Check installed NuGet XML docs or source/official version-matched documentation before using unfamiliar APIs. Do not infer APIs from old framework examples.

## Language conventions

- Use file-scoped namespaces, clear names, nullable annotations and guard clauses. Match `.editorconfig`; prefer explicit types when `var` obscures intent.
- Use `sealed` for concrete types not intended for inheritance; records for immutable DTOs/value semantics, not mutable identity-based entities. Records and `init` do not by themselves make invariants safe.
- C# 14 supports extension members and `field`-backed properties; use when they simplify code. Keep multi-property invariants in explicit domain methods, not independently writable properties. Do not require novelty. Primary constructors are useful for stateless services, not a replacement for validated aggregate construction.
- `async` all the way for IO, propagate `CancellationToken`; no sync-over-async, `async void` (except event handlers), fire-and-forget request work or gratuitous `Task.Run`. Domain behavior is normally synchronous.
- Use `TimeProvider` at orchestration boundaries and pass explicit time/IDs into domain methods. Use `DateTimeOffset` for instants and `DateOnly` for business calendar dates where appropriate. Use decimal for currency, explicit rounding and currency units.
- Prefer built-in DI and logging. Avoid service locator, hidden static state, arbitrary base classes, universal `Result` frameworks or extra NuGet packages. Respect existing error conventions.
- New projects target `net10.0`, C# 14, nullable enabled; do not mass-upgrade existing projects without instruction. Pin an installed supported SDK through repository policy rather than guessing a patch number.

## Verify

Build the touched projects and tests. Treat compiler/nullability diagnostics as evidence; fix root causes, not by blanket suppression. See [versioned references](references/dotnet-docs.md).

## EStudy concrete stack
`EStudy.slnx`, `Directory.Build.props` net10.0/C#14, central package versions, local `dotnet-ef`, SQL Server. Use `dotnet restore/build/test EStudy.slnx` as documented; confirm real SDK and restore. Frontend skill covers React. Do not auto-upgrade pinned deps; review security and patch versions before release. Initial migrations and package-lock generated only with tools, not fabricated.
