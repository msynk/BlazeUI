# BlazeUI.E2E.Tests

Browser end-to-end tests for BlazeUI. They start the Playground app
(`playground/BlazeUI.Playground`) as a child process on
`http://127.0.0.1:5977` and drive it with headless chromium via
[Microsoft.Playwright](https://playwright.dev/dotnet/), including
[axe-core](https://github.com/dequelabs/axe-core) accessibility scans
(Deque.AxeCore.Playwright).

## Running

```sh
# 1. Build the solution (also produces the Playwright installer script).
dotnet build

# 2. One-time: install the chromium browser (~130 MB).
pwsh tests/BlazeUI.E2E.Tests/bin/Debug/net10.0/playwright.ps1 install chromium

# 3. Run the E2E tests.
dotnet test tests/BlazeUI.E2E.Tests
```

## Graceful skipping

Every test is a `[SkippableFact]`/`[SkippableTheory]` and self-skips when

- no chromium browser can be launched (neither the Playwright-managed
  chromium nor a locally installed Chrome/Edge, which are used as fallbacks
  when the managed download is missing), or
- the Playground app cannot be started.

So a plain `dotnet test` on the solution never fails on machines without
browsers - the E2E tests just report as skipped. In CI the browser is
installed explicitly (see `.github/workflows/ci.yml`, job `e2e`).

## Visual regression

`VisualRegressionTests.cs` screenshots the key story pages (button, badge, card,
input, selection, tabs, accordion, alert, open-dialog, datagrid, slider, switch,
progress, breadcrumb, pagination, calendar, table, charts) in both the light and
dark themes and compares them against committed baseline PNGs under
`visual-baselines/`.

Determinism is enforced with a pinned 1280x900 viewport and device scale factor,
`reducedMotion: reduce`, an injected stylesheet that disables all
animations/transitions/caret blink, a wait for web-fonts + network idle, and a
mask over the date-dependent Calendar grids. The comparison allows a small
per-pixel tolerance (<0.1% of pixels may differ, ~24/channel) so sub-pixel
anti-aliasing does not flake a normal `dotnet test`.

Baseline lifecycle (via environment variables):

| Variable | Effect |
| --- | --- |
| *(none)* | Missing baseline is **written** and the test passes (bootstrapping). Existing baselines are compared. |
| `BLAZEUI_VISUAL_UPDATE=1` | Overwrites every baseline it visits and passes — use to intentionally re-record. |
| `BLAZEUI_VISUAL_STRICT=1` | A **missing** baseline **fails** (so CI cannot silently self-approve). |

On a mismatch the captured PNG is written next to the baseline as
`{name}-{theme}.actual.png` and the failure message reports the differing-pixel
percentage. Font/AA rendering differs between operating systems, so baselines are
environment-specific; regenerate and commit them in the environment where CI runs
if renders diverge.

```sh
# Re-record all visual baselines locally.
BLAZEUI_VISUAL_UPDATE=1 dotnet test tests/BlazeUI.E2E.Tests
```

## Notes

- The Playground process is started once per test run (xunit collection
  fixture) and its whole process tree is killed afterwards.
- Each test gets a fresh browser context (isolated localStorage/cookies).
- Blazor Server prerenders identical markup before the circuit connects, so
  tests wait for real interactivity by clicking the layout's "Light" theme
  button until `data-blaze-theme` reacts. Tests therefore run with the light
  theme active unless they switch themes themselves.
- Axe scans fail the build on `critical`/`serious` violations; `moderate` and
  `minor` ones are logged to the test output without failing.
