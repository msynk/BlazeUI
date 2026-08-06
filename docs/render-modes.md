# Render modes

BlazeUI is built to work under **static server-side rendering (static SSR)** and
prerendering, not only interactive Blazor. This is a deliberate differentiator:
some component libraries (e.g. MudBlazor) require an interactive circuit and throw
or render blank markup under static SSR. BlazeUI components render **correct,
accessible HTML from their synchronous render alone** and confine every JS interop
call to `OnAfterRenderAsync`, which never runs under static SSR.

## What "works under static SSR" means

- **No exceptions.** A component never calls `IJSRuntime` or `ElementReference.FocusAsync`
  during `OnInitialized` / `OnParametersSet` / the first synchronous render. All JS
  interop lives in `OnAfterRenderAsync` and is guarded for prerendering, so the
  static render is clean.
- **Meaningful markup.** Content components (Alert, Badge, Card, Table, Charts, a
  read-only DataGrid, etc.) show their content with zero JavaScript.
- **Native form controls.** Input, Textarea, Select, Checkbox, Radio/RadioGroup are
  real form elements and POST inside a plain `<form method="post">`. Pass a `name`
  (it splats onto the underlying element) so the value is carried.
- **Progressive-enhancement fallbacks** for disclosure and paging (see below).

## Progressive-enhancement fallbacks

| Component | Fallback | How |
| --- | --- | --- |
| **Accordion** | `Native="true"` | Renders each section as a native `<details>/<summary>`. Single-open mode shares a `name` (HTML exclusive accordion). Each item's `InitiallyOpen` maps to the `open` attribute. Zero JS. |
| **Collapsible** | `Native="true"` | Renders a native `<details>/<summary>`. `Open` seeds the `open` attribute (uncontrolled - the browser owns the state). Zero JS. |
| **Pagination** | `HrefBuilder` | `HrefBuilder="@(p => $"?page={p}")"` renders every page control as a real `<a href>` (QuickGrid-style URL paging). Out-of-range edges degrade to inert `aria-disabled` spans. Zero JS. |

## Per-component matrix

Legend for **Static SSR**:

- **Full** - renders complete, usable, accessible HTML with no JavaScript.
- **Content** - renders its content statically; a secondary interaction (dismiss,
  toggle, sort) needs an interactive render mode to *act*, but nothing is broken or
  hidden.
- **Fallback** - static-friendly via a documented opt-in (native `<details>`, anchor paging).
- **Interactive** - needs interactivity to reveal its primary content; the static
  render is a clean, non-throwing trigger/placeholder (expected for overlays).

Interactive Server and WebAssembly support every component fully; the meaningful
distinction is the Static SSR column.

| Component | Static SSR | Interactive Server | WASM | Notes |
| --- | --- | --- | --- | --- |
| Button | Full | Yes | Yes | Real `<button>`; `OnClick` needs interactivity to fire, or use `type="submit"` in a form. |
| Badge | Full | Yes | Yes | Static inline label. |
| Card | Full | Yes | Yes | Static surface with header/footer slots. |
| Avatar | Full | Yes | Yes | Image or initials, no JS. |
| Kbd | Full | Yes | Yes | Static keycap. |
| Separator | Full | Yes | Yes | Static divider. |
| Spinner | Full | Yes | Yes | CSS-only. |
| Progress | Full | Yes | Yes | `role="progressbar"` with values, no JS. |
| Skeleton | Full | Yes | Yes | CSS-only placeholder. |
| Alert | Content | Yes | Yes | Content is static; the optional dismiss button needs interactivity. |
| Table | Full | Yes | Yes | Semantic table primitive, no JS. |
| BarChart / LineChart / PieChart | Full | Yes | Yes | Native SVG, no JavaScript, plus an accessible data table. |
| DataGrid | Content | Yes | Yes | Rows, headers and paging markup render statically (read-only); sort/filter/select/resize/reorder need interactivity. |
| Input | Full | Yes | Yes | Real `<input>`; POSTs with a `name` (splat). |
| Textarea | Full | Yes | Yes | Real `<textarea>`; POSTs with a `name`. |
| Select | Full | Yes | Yes | Real `<select>` + `<option>`s; POSTs with a `name`. Option `value` is the item index. |
| Checkbox | Full | Yes | Yes | Real `<input type="checkbox">`; POSTs with a `name`. Indeterminate is applied via JS after render (visual only). |
| Radio / RadioGroup | Full | Yes | Yes | Real `<input type="radio">` sharing a `name`; browser arrow-key nav and form POST work with no JS. |
| Switch | Content | Yes | Yes | `<button role="switch">`: renders and is accessible statically, but is **not** a form control (won't POST). Use Checkbox for static forms. |
| FormField | Full | Yes | Yes | Label/hint/error wrapper, no JS. |
| Slider / RangeSlider | Content | Yes | Yes | Renders `role="slider"` with values; keyboard/drag need interactivity. |
| Toggle / ToggleGroup | Content | Yes | Yes | Real buttons/radios render; pressing needs interactivity (ToggleGroup single-select uses radios). |
| Accordion | Fallback | Yes | Yes | Default is interactive (animated). `Native="true"` -> native `<details>` for zero-JS static SSR. Interactive path still renders all headers + open panels statically. |
| Collapsible | Fallback | Yes | Yes | Default is interactive (animated). `Native="true"` -> native `<details>` for zero-JS static SSR. |
| Tabs | Content | Yes | Yes | All tab labels render and the first panel is visible; panel switching needs interactivity. Documented as interactive-required. |
| Breadcrumb / BreadcrumbItem | Full | Yes | Yes | Real `<a href>` links, no JS. |
| Pagination | Fallback | Yes | Yes | Default renders buttons (`@bind-Page`). `HrefBuilder` -> real `<a href>` links for zero-JS URL paging. |
| Sidebar / SidebarItem | Content | Yes | Yes | `<nav>` with real links renders statically; collapse toggle needs interactivity. |
| SidebarGroup | Content | Yes | Yes | Uses the Collapsible disclosure; group items render statically. |
| Calendar | Content | Yes | Yes | The month grid of day buttons renders statically; roving-tabindex keyboard nav and selection need interactivity. |
| Dialog | Interactive | Yes | Yes | Modal overlay; renders nothing inline when closed. Needs interactivity (focus trap, scroll lock). |
| Drawer | Interactive | Yes | Yes | Edge-anchored modal/slide-over; interactive by nature. |
| Popover | Interactive | Yes | Yes | Renders its trigger statically; the panel needs interactivity. |
| Tooltip | Interactive | Yes | Yes | Renders its trigger statically; the tip needs hover/focus interactivity. |
| DropdownMenu | Interactive | Yes | Yes | Renders its trigger button statically; the menu needs interactivity. |
| Combobox | Interactive | Yes | Yes | Renders its input statically; filtering/listbox need interactivity. |
| DatePicker | Interactive | Yes | Yes | Renders its input statically; the popup calendar needs interactivity. |
| CommandPalette | Interactive | Yes | Yes | Modal command menu (⌘K); interactive by nature. |
| ToastHost | Interactive | Yes | Yes | Renders imperative toasts from `IToastService`; needs interactivity. |
| MenuItem / MenuSeparator | Interactive | Yes | Yes | Parts of DropdownMenu. |

## Testing

`tests/BlazeUI.Forms.Tests/StaticSsrTests.cs` renders the key components under a
**strict** bUnit `JSInterop` (no interop set up) and asserts (a) they do not throw,
(b) they produce the expected semantic HTML/ARIA, and (c) the native/anchor
fallbacks render the documented static markup. Interactive-only components are
rendered closed and asserted to produce their initial trigger markup without
throwing on the synchronous render path.

> Note: bUnit always fires `OnAfterRender`, whereas real static SSR does not. The
> Group A (static) tests therefore additionally assert **zero** JS invocations;
> the interactive-only Group B tests use a loose interop because their post-render
> ARIA/positioning/focus setup runs under bUnit but is a no-op under real static SSR.
