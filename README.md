# ⚡ BlazeUI

> The definitive application development platform for Blazor - one cohesive, opinionated ecosystem of primitives, components, tooling, and templates.

BlazeUI is **not** just a component library. It is a complete ecosystem where every package follows the same API design, accessibility rules, styling system, and developer experience. The goal: create a new Blazor app with a single command and immediately have a beautiful, accessible, high-performance, production-ready platform.

## Principles

- **Composability** - everything is built from small, reusable primitives.
- **Ownership** - the CLI copies source into your project; generated components are *your* code.
- **Accessibility first** - every component satisfies WCAG AA; keyboard and screen-reader support are never afterthoughts.
- **Performance** - minimal allocations and re-renders, NativeAOT, trimming, virtualization.
- **AI-friendly** - predictable APIs, consistent naming, machine-readable metadata.

## Repository layout

```
BlazeUI.slnx                 Solution (modern .slnx format)
Directory.Build.props        Repo-wide MSBuild defaults (TFM, quality, packaging metadata)
Directory.Packages.props     Central Package Management (tooling + tests only)
global.json                  Pins the .NET 10 SDK

src/                         Shippable packages
  BlazeUI.Core               Foundation primitives (portal, overlay, focus, theming, tokens)
  BlazeUI.Themes             Design-token theme engine (light/dark/amoled/high-contrast)
  BlazeUI.Icons              Icon infrastructure
  BlazeUI.Motion             Animation framework
  BlazeUI.Components         Production-ready, accessible UI components
  BlazeUI.Forms              Strongly-typed, validated, multi-step forms
  BlazeUI.DataGrid           Enterprise data grid
  BlazeUI.Charts             Native Blazor charts
  BlazeUI.Blocks             Copy-paste application sections
  BlazeUI.DevTools           Development-time diagnostics
  BlazeUI.CodeGen            AI-assisted code generation + metadata
  BlazeUI.CLI                The `blaze` developer CLI (dotnet tool)

playground/BlazeUI.Playground   Storybook-equivalent gallery app
tests/BlazeUI.Core.Tests        Unit tests
```

## Architecture notes

- **Target framework:** `net10.0` for every project (pinned via `global.json`).
- **Offline-friendly builds:** runtime libraries reference the ASP.NET Core **shared framework**
  (`<FrameworkReference Include="Microsoft.AspNetCore.App" />`) instead of NuGet packages, so the
  solution restores and builds against the installed runtime without network access.
- **One DI entry point:** `services.AddBlazeUI()` wires up the whole stack. Each package also exposes
  its own `AddBlazeUI<Package>()` for granular composition.
- **Design tokens everywhere:** colors and sizing are CSS variables - never hardcoded.

## Getting started

```bash
# Restore & build the whole ecosystem
dotnet build

# Run the Playground gallery
dotnet run --project playground/BlazeUI.Playground

# Run the unit tests
dotnet test

# Try the CLI
dotnet run --project src/BlazeUI.CLI -- list
dotnet run --project src/BlazeUI.CLI -- --help
```

Wiring BlazeUI into an app is a single call:

```csharp
builder.Services.AddBlazeUI(options =>
{
    options.DefaultTheme = ThemeMode.System;
});
```

```razor
@* Wrap your app once. *@
<ThemeProvider>
    <Router ... />
</ThemeProvider>
```

## What's implemented

The ecosystem is well past scaffolding - the core of the vision is real and tested.

**Core** - theming (design tokens, `ThemeProvider`, `IThemeService`) and an overlay/portal system
(`IOverlayService` + `OverlayHost`) that teleports content to the app root.

**Components** (WCAG-minded, token-driven, each with scoped CSS) - Button, Spinner, Badge, Card,
Input, FormField, Checkbox, Select, Dialog, Toast, Tabs, Accordion, Alert.

**Forms** - `EditContext`-integrated wrappers (`BlazeInputText`, `BlazeCheckbox`, `BlazeSelect`,
`BlazeField`) layered on the decoupled Components primitives.

**Motion** - declarative `<Motion Animate="…">` CSS enter animations.
**Icons** - inline SVG icon set that inherits `currentColor` and font size.
**DataGrid** - strongly-typed `<DataGrid TItem>` with sortable columns, quick filter, and paging.
**Charts** - native SVG `BarChart` / `LineChart` (no JavaScript) with nice axis ticks.
**Blocks** - copy-paste application sections (`StatCard`, `PageHeader`).
**DevTools** - a floating dev-time inspector (theme, overlays, toasts + theme switcher).
**CodeGen** - machine-readable component metadata catalog (the "AI-friendly" pillar).
**Templates** - a `dotnet new blazeapp` template pack.

**CLI** - every headline verb does real work:

```bash
blaze new MyApp        # scaffold an app + vendor component source (you own it)
blaze add datagrid     # copy a component (and its deps) into your project
blaze list --components # list installable components
blaze meta             # emit machine-readable component metadata (JSON)
blaze doctor           # diagnose a project's BlazeUI setup
blaze upgrade --apply  # re-sync vendored components to the registry
```

**Playground** - a Storybook-equivalent gallery with a live story for every component.

Every runtime library builds **offline** against the installed shared framework, under
warnings-as-errors, with a broad test suite (pure logic, bUnit render/integration, timing, and
filesystem-fixture coverage).

## License

MIT
