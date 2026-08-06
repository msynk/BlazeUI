# Contributing to BlazeUI

Thanks for your interest in BlazeUI. This guide covers the essentials.

## Prerequisites

- .NET 10 SDK (pinned in `global.json`; `rollForward` is `latestFeature`).
- No network access is required to build: runtime libraries reference the
  ASP.NET Core **shared framework**, and packages are only used for tooling/tests.

## Build & test

```bash
dotnet build                 # whole solution, warnings are errors
dotnet test                  # all unit + bUnit test projects
dotnet test tests/BlazeUI.E2E.Tests   # Playwright + axe E2E (needs a browser)
```

The E2E project drives the Playground with Playwright and runs axe-core
accessibility scans plus visual-regression snapshots. It self-skips when no
browser is available. To install one: build, then
`pwsh tests/BlazeUI.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium`.
Update visual baselines intentionally with `BLAZEUI_VISUAL_UPDATE=1`.

## Project conventions

- **Quality-first:** `TreatWarningsAsErrors` is on. Keep the build clean.
- **Design tokens everywhere:** never hardcode colors or sizing in component CSS.
  Use `--blaze-*` custom properties, and define any new token in **every** theme
  block of `src/BlazeUI.Themes/wwwroot/blazeui-tokens.css`
  (light / dark / amoled / high-contrast).
- **Accessibility is not optional:** interactive components follow the WAI-ARIA
  Authoring Practices — correct roles, full keyboard support, and focus
  management. Add bUnit assertions for roles/ARIA and, where it matters, an axe
  scan or interaction test in the E2E project.
- **Scoped CSS** per component (`Component.razor.css`), BEM-ish `blaze-*` classes,
  CSS **logical** properties (`margin-inline-start`, not `margin-left`) for RTL.
- **Render-mode safety:** do interop and `ElementReference` work only in
  `OnAfterRenderAsync` or user-event handlers, never in `OnInitialized`/
  `OnParametersSet`, so components prerender cleanly.
- **Controlled/uncontrolled:** two-way parameters use the
  `if (XChanged.HasDelegate) { invoke; return; } else { update local state }`
  pattern. Never write to your own `[Parameter]`.
- **XML docs** on public parameters and members.

## When you add or change a component

1. Add/adjust the scoped CSS and keep it token-driven.
2. Add an entry to `src/BlazeUI.CodeGen/ComponentCatalog.cs` — `CatalogDriftTests`
   fails if a public component or any `[Parameter]` is undocumented.
3. Add a `registry/registry.json` item with the correct `files` and
   `registryDependencies` so `blaze add <name>` produces code that compiles.
4. Add a Playground story and tests.
5. If you changed the catalog, regenerate docs artifacts:
   `BLAZEUI_REGEN_DOCS=1 dotnet test tests/BlazeUI.CodeGen.Tests`.

## Security

Registry `target`/`source` paths are untrusted input. Every filesystem write or
delete in `BlazeUI.CLI` must go through `SafePath` (see
[SECURITY.md](SECURITY.md)). Do not add a write path that bypasses it.
