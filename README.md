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
  BlazeUI.Forms              Strongly-typed, EditContext-validated forms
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

**Core** - theming (design tokens, `ThemeProvider`, `IThemeService`) with persistence
(localStorage) and OS `prefers-color-scheme` detection, an overlay/portal system
(`IOverlayService` + `OverlayHost`) that teleports content to the app root, focus
trap + scroll-lock JS interop (`IFocusManager`) for modal overlays, anchored
positioning with viewport flip/shift + scroll/resize tracking (`IAnchoredPositioner`),
and outside-click light dismiss (`IOutsideClickDetector`) for non-modal overlays.

**Components** (WCAG-minded, token-driven, each with scoped CSS) - Button, Spinner, Badge, Card,
Input, Textarea, FormField, Checkbox, Switch, Radio/RadioGroup, Select, Combobox, Slider,
RangeSlider, Toggle/ToggleGroup, Dialog, Drawer (Sheet), Toast, Tabs, Accordion, Collapsible,
Alert, Progress, Skeleton, Avatar, Kbd, Separator, Breadcrumb, Pagination, Table, Tooltip,
Popover, DropdownMenu (with MenuItem/MenuSeparator), CommandPalette (⌘K), Calendar, DatePicker,
and a Sidebar (with item/group). Overlays reuse the shared focus-trap, anchored-positioning and
outside-click primitives from Core.

**Forms** - `EditContext`-integrated wrappers (`BlazeInputText`, `BlazeInputNumber<T>`,
`BlazeTextarea`, `BlazeCheckbox`, `BlazeSwitch`, `BlazeSelect`, `BlazeRadioGroup<T>`, `BlazeField`),
a multi-step `BlazeWizard`/`BlazeStep`, debounced async validation (`BlazeAsyncValidator`) with
per-field pending state, dynamic `BlazeFieldArray<T>`, and a FluentValidation-friendly
`BlazeModelValidator` adapter (no hard dependency).

**Motion** - declarative `<Motion Animate="…">` CSS enter animations.
**Icons** - a 56-glyph inline SVG icon set that inherits `currentColor` and font size.
**DataGrid** - strongly-typed `<DataGrid TItem>` with sorting, quick filter and an Excel-style
column filter menu, paging, async `ItemsProvider`, row selection, virtualization, column
resize/reorder/pinning, `role="grid"` keyboard cell navigation, and serializable state.
**Charts** - native SVG multi-series `BarChart` / `LineChart` / `PieChart` (no JavaScript) with
legends, axis titles, pattern fallbacks and a screen-reader data-table alternative.
**Blocks** - copy-paste application sections (`StatCard`, `PageHeader`).
**DevTools** - a floating dev-time inspector (theme, overlays, toasts + theme switcher).
**CodeGen** - machine-readable component catalog + `llms.txt` (the "AI-friendly" pillar).
**MCP** - a Model Context Protocol server (`BlazeUI.Mcp`) exposing the catalog, source, install
(dry-run-by-default, path-safe), theme tokens and accessibility notes to AI assistants.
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

## Render modes

BlazeUI works under **static server-side rendering (static SSR)** and prerendering,
not only interactive Blazor - a deliberate differentiator (some libraries throw or
render blank markup without an interactive circuit). Every component renders correct,
accessible HTML from its synchronous render and confines JS interop to
`OnAfterRenderAsync` (which never runs under static SSR). Native form controls POST
inside a plain `<form method="post">`, and disclosure/paging offer zero-JS
progressive-enhancement fallbacks:

- **Accordion / Collapsible** - set `Native="true"` to render as native
  `<details>/<summary>` (expand/collapse with no JavaScript).
- **Pagination** - set `HrefBuilder="@(p => $"?page={p}")"` to render page controls
  as real `<a href>` links (QuickGrid-style URL paging).

See the full per-component matrix in [docs/render-modes.md](docs/render-modes.md),
the live summary at the Playground's `/render-modes` route, and the conformance
suite in `tests/BlazeUI.Forms.Tests/StaticSsrTests.cs`.

## Accessibility

BlazeUI targets **WCAG 2.2 Level AA**. Interactive components ship with the roles,
states and keyboard interactions from the WAI-ARIA APG, verified by three
automated layers on every CI build: axe-core scans of every story page (failing
on any critical/serious violation), Playwright keyboard-behavior tests (focus
traps, Escape, focus restoration), and bUnit ARIA assertions. Visual-regression
screenshots of the key stories in light and dark themes guard focus/contrast
styling.

Read the per-component conformance statement in
[docs/accessibility.md](docs/accessibility.md) (component-by-component keyboard,
ARIA/roles, known limitations and support status), or browse the live summary at
the Playground's `/accessibility` route. Screen-reader (NVDA/JAWS/VoiceOver)
testing is honestly reported as *planned*.

## License

MIT
