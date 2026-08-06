# BlazeUI Accessibility Conformance Statement

BlazeUI treats accessibility as a build requirement, not an afterthought.
Interactive components ship with the roles, states and keyboard interactions
described by the [WAI-ARIA Authoring Practices Guide (APG)](https://www.w3.org/WAI/ARIA/apg/),
and every story page in the Playground is scanned by [axe-core](https://github.com/dequelabs/axe-core)
in CI on every push.

This document is a per-component conformance statement modeled on the structure
Telerik/Progress publish for their component suites. Claims here are deliberately
conservative: a component is only marked **Supports** for behavior that is
implemented in source and covered by an automated test.

- **Last reviewed:** 2026-08-03
- **Library version:** 0.1.0-dev

## Conformance target

| Item | Value |
| --- | --- |
| Standard | [WCAG 2.2](https://www.w3.org/TR/WCAG22/) |
| Conformance level | **Level AA** (target) |
| Scope | The BlazeUI component libraries (`BlazeUI.Components`, `BlazeUI.Charts`, `BlazeUI.DataGrid`) as exercised by the Playground stories |

BlazeUI targets WCAG 2.2 Level AA. The bundled **High-Contrast** theme raises
several color pairs to AAA contrast, but AA is the level we claim and verify.

### WCAG 2.2 notes

The following WCAG 2.2 success criteria received specific design attention:

- **2.1.1 Keyboard / 2.1.2 No Keyboard Trap** — every interactive component is
  operable from the keyboard; modal dialogs trap focus but release it on Escape
  and restore focus to the trigger.
- **2.4.7 Focus Visible** — focus is always visibly indicated; the animation-only
  styling that visual tests strip never hides the focus ring.
- **2.5.7 Dragging Movements** — controls that support pointer dragging
  (`Slider`, `RangeSlider`) provide a full keyboard alternative (Arrow / Home /
  End / PageUp / PageDown), so no action requires a drag.
- **3.3.x Input assistance** — `FormField` associates label, hint and error text
  via `for` / `aria-describedby` and reflects `aria-invalid` / `aria-required`.

Criteria still under review are called out under *Known limitations* below —
most notably **2.5.8 Target Size (Minimum)** (audited informally, not yet
measured per-control) and the WCAG 2.2 additions **2.4.11 Focus Not Obscured**.

## Testing methodology

Three complementary layers verify the claims in this document. Two are fully
automated and run on every CI build; the third (screen-reader verification) is
**planned** and is honestly reported as such.

1. **Automated axe-core scans (CI, every push).**
   `tests/BlazeUI.E2E.Tests` drives the running Playground with Playwright and
   runs the axe accessibility engine against each story route. A test fails on
   any violation of **critical** or **serious** impact, so regressions cannot
   merge. See [axe-clean evidence](#axe-clean-e2e-evidence).
2. **Manual/automated keyboard verification.**
   Playwright interaction tests assert real keyboard behavior — e.g. the Dialog
   focus-trap test tabs through every focusable element, presses Escape, and
   asserts focus returns to the trigger and body scroll unlocks.
3. **bUnit ARIA assertions.**
   Component render tests (in `tests/BlazeUI.Forms.Tests`, `…/BlazeUI.DataGrid.Tests`,
   `…/BlazeUI.Charts.Tests`) assert the rendered roles, `aria-*` states and label
   associations for the markup summarized in the table below.
4. **Visual regression.**
   `tests/BlazeUI.E2E.Tests/VisualRegressionTests.cs` screenshots the key stories
   in light and dark themes so contrast/focus styling changes are caught on review.

### Screen-reader test matrix — planned

Manual assistive-technology testing has **not** yet been performed. It is planned
and tracked; until it is complete we make no screen-reader-specific conformance
claims beyond the programmatically-verifiable roles and states below.

| Screen reader | Browser | Status |
| --- | --- | --- |
| NVDA | Firefox / Chrome | Planned |
| JAWS | Chrome | Planned |
| VoiceOver | Safari | Planned |
| Narrator | Edge | Planned |

## Support legend

| Status | Meaning |
| --- | --- |
| **Supports** | Implemented in source and covered by automated tests. |
| **Partial** | Core support present; one or more caveats noted in *Known limitations*. |
| **N/A** | The component is non-interactive/decorative; the column does not apply. |

## Component conformance

### Actions

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Button | Enter / Space activate; `disabled` removes from tab order | Native `<button>`; `Loading` sets `aria-busy` and blocks activation | — | Supports |

### Forms

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Input | Native text-input editing | Native `<input>`; `aria-invalid`, `aria-required`; paired with `FormField` label | — | Supports |
| Textarea | Native multi-line editing | Native `<textarea>`; `aria-invalid`, `aria-required` | — | Supports |
| Checkbox | Space toggles | Native `<input type="checkbox">`; supports `Indeterminate` (mixed) state | — | Supports |
| Switch | Space / Enter toggle | `role="switch"` + `aria-checked`; `aria-invalid`, `aria-required` | — | Supports |
| Select | Native listbox keys (Arrows, Enter, Escape, typeahead) | Native `<select>`; `aria-invalid`, `aria-required` | Dropdown UI is the platform's native control | Supports |
| Combobox | Type to filter; Up/Down move; Enter selects; Escape closes | `role="combobox"` + anchored `role="listbox"`; `aria-expanded`, `aria-activedescendant`, `aria-autocomplete`, `aria-controls`, `aria-busy` | — | Supports |
| RadioGroup / Radio | Arrow keys move & select (native roving); Tab enters/leaves the group | `role="radiogroup"` over native `<input type="radio">` | — | Supports |
| Slider | Arrow keys, Home / End, PageUp / PageDown; click & drag | `role="slider"`; `aria-valuenow/min/max`, `aria-valuetext`, `aria-orientation` | — | Supports |
| RangeSlider | Per-thumb Arrows, Home / End, PageUp / PageDown; thumbs cannot cross | Two `role="slider"` thumbs, each with full value ARIA | — | Supports |
| Toggle | Enter / Space toggle | Button with `aria-pressed` | — | Supports |
| ToggleGroup / ToggleGroupItem | Arrow keys, Home / End | Single-select `radiogroup`, or multi-select group of `aria-pressed` buttons | — | Supports |
| Calendar | Arrow keys, Home / End, PageUp / PageDown navigate; Enter / Space select | `role="grid"` with roving `tabindex`; live month label (`aria-live`), `gridcell` days, disabled/out-of-range dates non-selectable | — | Supports |
| DatePicker | Type a date; open the calendar; Escape / click-outside dismiss | Text `<input>` + `role="dialog"` calendar (Calendar semantics inside) | — | Supports |
| FormField | Focus flows to the wrapped control | `<label for>` + hint/error wired via `aria-describedby`; reflects `aria-invalid` | — | Supports |

### Navigation

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Tabs / Tab | Left/Right (Up/Down), Home / End move; Tab reaches the panel | `role="tablist"` / `tab` / `tabpanel`; `aria-selected`, `aria-controls`, `aria-labelledby`; roving `tabindex` | — | Supports |
| Breadcrumb / BreadcrumbItem | Standard link tabbing | `<nav>` landmark; current page marked `aria-current="page"` | — | Supports |
| Pagination | Tab between page buttons; Enter / Space activate | `<nav>` landmark; `aria-current="page"`, `aria-disabled` on the ends, ellipsis hidden from AT | — | Supports |
| Sidebar / SidebarItem / SidebarGroup | Standard link tabbing; group headers toggle with Enter / Space | `<nav>` landmark; active item `aria-current`; collapsible groups expose `aria-expanded`; labels stay accessible when collapsed to icons | — | Supports |

### Disclosure

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Accordion / AccordionItem | Enter / Space toggle a header; Up/Down, Home / End move between headers | Header `<button>` with `aria-expanded` / `aria-controls`; panel `region` labelled by its header | — | Supports |
| Collapsible | Enter / Space toggle | Trigger `<button>` with `aria-expanded` over an animated `region` | — | Supports |

### Overlay

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Dialog | Focus trapped inside; Escape closes; focus restored to trigger | `role="dialog"` + `aria-modal="true"`; `aria-labelledby` title; body scroll locked while open | — | Supports |
| Drawer | Escape closes; modal mode traps focus | `role="dialog"` + `aria-modal`; `aria-label`/`aria-labelledby` | Non-modal slide-over mode intentionally does **not** trap focus | Partial |
| Popover | Escape closes; click-outside dismisses | `role="dialog"` (non-modal, no focus trap) | Non-modal by design — do not use for content that requires a trap | Supports |
| Tooltip | Opens on focus (and hover); Escape dismisses | `role="tooltip"` anchored to its trigger | Plain text only — never place interactive content inside | Supports |
| CommandPalette | Up/Down move; Enter runs; Escape closes | `role="dialog"` + `aria-modal` wrapping a `combobox`/`listbox` with `aria-activedescendant`, `aria-controls`, live `status` | — | Supports |

### Menus

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| DropdownMenu / MenuItem / MenuSeparator | Enter / Space / Down open; Up/Down move; Home / End jump; Enter activates; Escape closes; Tab closes | Trigger with `aria-haspopup` / `aria-expanded` / `aria-controls`; `role="menu"` + `menuitem`; separators are decorative | — | Supports |

### Feedback

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Alert | Focusable dismiss button when dismissible | `role="alert"` (assertive) or `role="status"` (polite); decorative icon `aria-hidden` | Live-region announcement verified programmatically; screen-reader confirmation planned | Supports |
| Progress | Non-interactive | `role="progressbar"` + `aria-valuenow/min/max`; indeterminate when value is null | — | Supports |
| Spinner | Non-interactive | `role="status"` with an accessible label; graphic `aria-hidden` | — | Supports |
| Skeleton | Non-interactive | Decorative; `aria-hidden` so loading placeholders are not announced | — | N/A |
| ToastHost / Toast | Dismiss/action controls are focusable | Live region (`status`/`alert`); toasts announced on arrival | SR announcement timing verified in automated tests only | Supports |

### Data display

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| DataGrid / DataGridColumn | Tab to sortable headers (Enter / Space sort); Arrow keys, Home / End, PageUp / PageDown navigate cells; pager & selection controls operable | `role="grid"` with `aria-rowcount`/`colcount`/`rowindex`/`colindex`, `aria-sort` on headers, `aria-selected` rows, `aria-busy` during async loads, live `status` region | — | Supports |
| Table | Native table navigation | Native `<table>` semantics (caption, `<th scope>`) | Presentational; author supplies semantic headers | Supports |
| Badge | Non-interactive | Inline status text (color is not the only signal) | — | N/A |
| Avatar | Non-interactive | `role="img"` with `Alt`; initials fallback when no image | — | Supports |
| Kbd | Non-interactive | Semantic `<kbd>` keycap | — | N/A |

### Charts

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| BarChart | Non-interactive SVG | `role="img"` with an accessible name; a visually-hidden data `<table>` conveys the values to assistive tech | Individual data points are not keyboard-focusable; data is reached through the fallback table | Partial |
| LineChart | Non-interactive SVG | `role="img"` + hidden data `<table>`; dash patterns differentiate series without relying on color | Same data-table caveat as BarChart | Partial |
| PieChart | Non-interactive SVG | `role="img"` + hidden data `<table>`; percentage labels available | Per-slice tooltips are pointer/hover; data reached through the fallback table | Partial |

### Layout

| Component | Keyboard | ARIA / Roles | Known limitations | Status |
| --- | --- | --- | --- | --- |
| Card | Non-interactive surface | Composed from its content; adds no roles of its own | — | N/A |
| Separator | Non-interactive | `role="separator"` when semantic, or `aria-hidden` when purely decorative | — | Supports |

## axe-clean E2E evidence

`tests/BlazeUI.E2E.Tests/AxeAccessibilityTests.cs` runs axe-core against these
story routes on every CI build and fails on any critical/serious violation:

`/components/button`, `/components/input`, `/components/selection`,
`/components/tabs`, `/components/accordion`, `/components/datagrid`,
`/components/switch`, `/components/radiogroup`, `/components/progress`,
`/components/breadcrumb`, `/components/dropdownmenu`, plus an **open-Dialog**
focus-trap scenario (`/components/dialog`).

`moderate` and `minor` findings are logged to the test output without failing
the build, so they stay visible without blocking on subjective items.

## Known limitations (summary)

- **Screen-reader testing is planned, not done.** All AT-facing claims above are
  based on the *programmatic* roles/states and automated checks, not on a manual
  NVDA/JAWS/VoiceOver pass.
- **Charts** expose their data to assistive tech through a visually-hidden data
  table rather than a keyboard-navigable plot; there is no per-datapoint focus.
- **Select** renders the platform's native dropdown, so its open-state look and
  feel follow the operating system, not BlazeUI theming.
- **Drawer** in its non-modal slide-over mode does not trap focus (by design).
- **WCAG 2.2 2.5.8 Target Size (Minimum)** and **2.4.11 Focus Not Obscured**
  have had design attention but are not yet measured/verified per control.

## Feedback

Accessibility is treated as a defect class. If you hit a barrier, please open an
issue with the component, the assistive technology/browser, and the expected vs.
actual behavior.
