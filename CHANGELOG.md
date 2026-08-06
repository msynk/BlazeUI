# Changelog

All notable changes to BlazeUI are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project aims to
adhere to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

The ecosystem grew from a component scaffold into a broad, accessible Blazor
platform. Highlights:

### Added

**Core primitives (`BlazeUI.Core`)**
- JavaScript interop module (`blazeui-core.js`) providing a modal focus trap,
  body scroll lock (ref-counted for stacked overlays), anchored positioning
  (flip + shift collision handling), outside-click detection, OS color-scheme
  detection, and theme persistence — every call degrades gracefully to a no-op
  during prerendering / static SSR.
- Services: `IFocusManager`, `IAnchoredPositioner`, `IOutsideClickDetector`,
  `ITriggerAriaManager`, plus the existing `IThemeService`/`IOverlayService`.
- `IThemeService.EffectiveTheme` resolves `System` to the detected OS theme;
  `ThemeProvider` persists the user's choice and tracks OS changes live.

**Components (`BlazeUI.Components`)** — new since the initial set: Switch,
RadioGroup/Radio, Progress, Skeleton, Avatar, Kbd, Separator, Breadcrumb,
Textarea, Tooltip, Popover, DropdownMenu, Combobox, Slider, RangeSlider,
Toggle/ToggleGroup, Collapsible, Pagination, Table, Calendar, DatePicker, Drawer
(Sheet), Sidebar (+ item/group), and CommandPalette (⌘K). Every interactive
component ships WAI-ARIA roles, keyboard support, and scoped, token-driven CSS.

**Forms (`BlazeUI.Forms`)** — `BlazeTextarea`, `BlazeInputNumber<T>`,
`BlazeSwitch`, `BlazeRadioGroup<T>`, a multi-step `BlazeWizard`/`BlazeStep`,
debounced async validation (`BlazeAsyncValidator`) with per-field pending state,
`BlazeFieldArray<T>` for dynamic repeating fields, and a FluentValidation-friendly
`BlazeModelValidator` adapter (no hard FluentValidation dependency).

**DataGrid (`BlazeUI.DataGrid`)** — async `ItemsProvider`, row selection
(single/multiple with select-all), `Virtualize` mode, column resize/reorder/pin,
`role="grid"` roving-cell keyboard navigation, serializable state
(`GetState`/`SetStateAsync` + `OnStateChanged`), and an Excel-style multi-checkbox
filter menu.

**Charts (`BlazeUI.Charts`)** — multi-series Bar/Line, `PieChart` (+ donut),
legends, axis titles, pattern fallbacks, and a visually-hidden data-table text
alternative for screen readers.

**Icons** — expanded to 56 stroke icons kept in sync with `IconNames`.

**Tooling & distribution**
- `BlazeUI.CLI`: embedded + HTTP registries (so a globally-installed `blaze`
  works outside the repo), path-traversal-safe vendoring, an `_Imports.razor`
  writer so vendored components compile, and `remove` / `diff` verbs.
- `BlazeUI.Mcp`: a Model Context Protocol server exposing the catalog, source,
  install (dry-run-by-default, path-safe), theme tokens, and accessibility notes
  to AI assistants.
- `BlazeUI.CodeGen`: machine-readable component catalog, `llms.txt`/`llms-full.txt`,
  and a committed `blazeui-catalog.json`, all guarded against drift by tests.

**Quality**
- Static-SSR conformance: native `<details>` fallbacks for Accordion/Collapsible,
  anchor-based Pagination, and a documented per-component render-mode matrix
  (`docs/render-modes.md`).
- Testing: 800+ unit/bUnit tests, Playwright + axe-core E2E accessibility gates,
  and Playwright visual-regression baselines (light + dark).
- A published WCAG 2.2 AA conformance statement (`docs/accessibility.md`).
- Full RTL sweep (CSS logical properties) and design tokens defined across all
  theme modes (light / dark / amoled / high-contrast).

### Fixed
- Upgraded to bUnit 2.8.6, resolving the transitive AngleSharp advisory
  GHSA-pgww-w46g-26qg.
- Numerous correctness fixes surfaced by iterative adversarial review, including
  two CLI path-traversal (arbitrary file write) vectors, a Calendar month-navigation
  regression, overlay interop-leak races, and DataGrid ARIA/keyboard issues.

[Unreleased]: https://github.com/blazeui/blazeui/commits/main
