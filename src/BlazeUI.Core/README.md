# BlazeUI.Core

> Low-level Blazor primitives: overlays/portals, focus trap + scroll-lock interop, theming (persistence + OS preference detection) and configuration. Infrastructure only - no finished UI.

Part of the [BlazeUI](../../README.md) ecosystem.

## What's inside

- `IOverlayService` + `OverlayHost` - portal system that teleports content to the app root.
- `IFocusManager` + JS interop - focus trap and body scroll lock for modal overlays.
- `IThemeService` + `ThemeProvider` - theme state with localStorage persistence and OS `prefers-color-scheme` detection.
- `BlazeUIOptions` - configuration (e.g. `DefaultTheme`).

Roadmap: popover/anchor positioning and richer keyboard management.

## Install

```bash
dotnet add package BlazeUI.Core
```

## Register

```csharp
builder.Services.AddBlazeUICore();
```
