# BlazeUI.CLI

> The blaze developer CLI: scaffolds apps and copies component source into projects.

Part of the [BlazeUI](../../README.md) ecosystem.

## Install

```bash
dotnet tool install -g BlazeUI.CLI
blaze --help
```

## Commands

| Command | What it does |
| --- | --- |
| `blaze new <Name>` | Scaffold a new BlazeUI app with starter components vendored in |
| `blaze add <name>` | Copy a component (and its registry dependencies) into your project |
| `blaze remove <name>` | Delete a vendored component's files (safely - see below) |
| `blaze diff [name]` | Show how vendored files differ from the registry |
| `blaze upgrade [--apply]` | Re-sync vendored components to the registry |
| `blaze list [--components]` | List packages, or installable components |
| `blaze doctor [--path <dir>]` | Diagnose a project's BlazeUI setup |
| `blaze meta [--out <file>]` | Emit machine-readable component metadata (JSON) |

## Registry resolution

Every registry-driven command (`new`, `add`, `remove`, `diff`, `list --components`,
`upgrade`) finds its registry in this order:

1. **`--registry <path-or-url>`** - an explicit `registry.json` path, or an
   `http(s)://` URL.
2. **`BLAZE_REGISTRY`** - environment variable with the same semantics as
   `--registry`; handy as a machine-wide default.
3. **Walk-up discovery** - the nearest `registry/registry.json` found by
   searching upward from the current directory (how it works inside the
   BlazeUI repository).
4. **Embedded fallback** - the registry (and every component source it
   references) baked into the tool at build time. This is what makes a
   globally installed `blaze` work anywhere, offline included.

### HTTP registries

```bash
blaze add button --registry https://example.com/blazeui/registry.json
# or
export BLAZE_REGISTRY=https://example.com/blazeui/registry.json
blaze add button
```

The registry JSON is downloaded first; each item's `source` path is then
fetched relative to the registry URL base (e.g.
`https://example.com/blazeui/src/BlazeUI.Components/Button/Button.razor`).
Requests time out after 30 seconds.

## Vendored code and `_Imports.razor`

`blaze add` copies component source into `Components/BlazeUI` - you own it.
Because the library's per-package `_Imports.razor` is not part of that copy,
the installer also writes a `Components/BlazeUI/_Imports.razor` so the
vendored `.razor` files compile:

- A `@namespace BlazeUI.Components` directive, so the classes Razor generates
  for that folder never land in an app namespace (e.g.
  `MyApp.Components.BlazeUI`) that would shadow the `BlazeUI` root namespace.
- The framework `@using` directives the components rely on
  (`Microsoft.AspNetCore.Components.Web`, `Microsoft.JSInterop`, ...).
- `@using` directives for exactly the `BlazeUI.*` namespaces the project can
  resolve: namespaces declared by the vendored sources themselves, plus those
  of any BlazeUI packages the project references (a `BlazeUI.Core` reference
  adds `BlazeUI.Core` and `BlazeUI.Core.Theming`). Nothing more - an
  unresolvable `@using` would break the build.

An existing `_Imports.razor` is never clobbered: missing `@using` lines are
appended (reported as `Updated`), and your edits are preserved. Pass
`--force` to rewrite it to the canonical content.

Most components also build on the `BlazeUI.Core` package (primitives such as
positioning, focus and theming). `blaze doctor` warns when vendored components
exist but the project references neither the `BlazeUI.Core` package nor
project, or when the vendored folder has no `_Imports.razor`.

## `blaze remove`

```bash
blaze remove button [--to <dir>] [--force]
```

Deletes the files a registry item vendored, with two safety rails:

- **Shared files are kept** when another still-installed item declares them
  (e.g. `Size.cs` stays while `input` is installed).
- **Locally modified files are kept** (the file no longer matches the
  registry source) unless you pass `--force`.

Every file is reported with what happened and why.

## `blaze diff`

```bash
blaze diff           # every installed item
blaze diff button    # one item
```

Prints a per-file status with a compact line-delta (`+N/-M` = lines a re-sync
would add/drop):

- `up to date` - matches the registry.
- `modified locally` - edited since it was installed (tracked via the
  `.blazeui-manifest.json` the installer writes).
- `outdated` - the registry source moved on (or no install baseline is known).
- `missing` - the item declares a file that is not in the project.
