using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

/// <summary>
/// Deterministic screenshot (visual-regression) tests for the key story pages
/// in both the light and dark themes.
///
/// The .NET Playwright binding has no equivalent of Jest's auto-baselining
/// <c>toHaveScreenshot()</c>, so this suite implements a small baseline-compare
/// helper on top of raw <see cref="ILocator.ScreenshotAsync"/> bytes:
///
/// <list type="bullet">
///   <item>Baselines live under <c>tests/BlazeUI.E2E.Tests/visual-baselines/{name}-{theme}.png</c>.</item>
///   <item>When a baseline is missing it is WRITTEN and the test passes (bootstrapping),
///     unless <c>BLAZEUI_VISUAL_STRICT=1</c> is set - then a missing baseline FAILS so
///     CI cannot silently self-approve.</item>
///   <item>When a baseline exists the freshly captured PNG is decoded and compared pixel
///     by pixel with a small per-channel and per-image tolerance to absorb anti-aliasing
///     noise. On mismatch a <c>{name}-{theme}.actual.png</c> is written next to the
///     baseline and the test fails with the differing-pixel percentage.</item>
///   <item><c>BLAZEUI_VISUAL_UPDATE=1</c> overwrites every baseline it visits and passes,
///     for intentionally re-recording the baselines locally.</item>
/// </list>
///
/// Determinism is enforced with a pinned viewport + device scale factor, reduced
/// motion, an injected stylesheet that kills animations/transitions/caret blink,
/// a wait for web-fonts and network idle, and masking of inherently date-dependent
/// content (the Calendar grids). Like every other E2E test the whole suite self-skips
/// when no browser (or the Playground) is available.
/// </summary>
public class VisualRegressionTests : E2ETestBase
{
    // A pixel counts as "different" when any RGBA channel differs by more than
    // this. Absorbs sub-pixel anti-aliasing between otherwise identical renders.
    private const int ChannelTolerance = 24;

    // The whole screenshot passes while at most this fraction of pixels differ.
    // 0.1% keeps AA fringing from flaking the default `dotnet test`.
    private const double MaxDifferingFraction = 0.001;

    public VisualRegressionTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    /// <summary>The key story pages captured in both themes.</summary>
    private static readonly (string Name, string Route)[] Stories =
    [
        ("button", "/components/button"),
        ("badge", "/components/badge"),
        ("card", "/components/card"),
        ("input", "/components/input"),
        ("selection", "/components/selection"),
        ("tabs", "/components/tabs"),
        ("accordion", "/components/accordion"),
        ("alert", "/components/alert"),
        ("datagrid", "/components/datagrid"),
        ("slider", "/components/slider"),
        ("switch", "/components/switch"),
        ("progress", "/components/progress"),
        ("breadcrumb", "/components/breadcrumb"),
        ("pagination", "/components/pagination"),
        ("calendar", "/components/calendar"),
        ("table", "/components/table"),
        ("charts", "/components/charts"),
    ];

    public static IEnumerable<object[]> StoryThemeMatrix()
    {
        foreach (var (name, route) in Stories)
        {
            yield return [name, route, "light"];
            yield return [name, route, "dark"];
        }
    }

    [SkippableTheory]
    [MemberData(nameof(StoryThemeMatrix))]
    public async Task Story_matches_visual_baseline(string name, string route, string theme)
    {
        SkipUnlessAvailable();

        var page = await OpenVisualPageAsync(route, theme);
        var container = page.Locator("main");
        await Assertions.Expect(container).ToBeVisibleAsync();

        // The Calendar's grid shows the current month and highlights "today", so
        // it is inherently date-dependent - mask every calendar to keep the shot
        // stable across days while still regression-testing the surrounding chrome.
        var options = new LocatorScreenshotOptions { Animations = ScreenshotAnimations.Disabled };
        if (name == "calendar")
        {
            options.Mask = [page.Locator(".blaze-calendar")];
        }

        await AssertScreenshotAsync(container, name, theme, options);
    }

    [SkippableTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task Open_dialog_matches_visual_baseline(string theme)
    {
        SkipUnlessAvailable();

        var page = await OpenVisualPageAsync("/components/dialog", theme);
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Open dialog" }).ClickAsync();

        var dialog = page.Locator("[role='dialog']");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        // Focus must have landed inside before we shoot: a focus ring is part of
        // the baseline and a mid-flight capture would be non-deterministic.
        await WaitForConditionAsync(page,
            "() => document.activeElement !== null && document.activeElement.closest(\"[role='dialog']\") !== null");

        await AssertScreenshotAsync(dialog, "dialog", theme,
            new LocatorScreenshotOptions { Animations = ScreenshotAnimations.Disabled });
    }

    /// <summary>
    /// Opens a story page in a fresh, screenshot-deterministic context and applies
    /// the requested theme via the layout's theme switcher.
    /// </summary>
    private async Task<IPage> OpenVisualPageAsync(string route, string theme)
    {
        var page = await OpenPageAsync(route, waitForInteractivity: true, contextOptions: new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
            DeviceScaleFactor = 1,
            ReducedMotion = ReducedMotion.Reduce,
            ColorScheme = ColorScheme.Light,
        });

        // Kill every animation, transition and the blinking caret so nothing is
        // captured mid-flight. `!important` beats component styles.
        await page.AddStyleTagAsync(new PageAddStyleTagOptions
        {
            Content = "*,*::before,*::after{animation:none!important;transition:none!important;"
                + "caret-color:transparent!important;scroll-behavior:auto!important}",
        });

        // The interactivity probe left the light theme active. Switch if needed.
        if (theme == "dark")
        {
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Dark", Exact = true }).ClickAsync();
            await Assertions.Expect(page.Locator(".blaze-theme-root"))
                .ToHaveAttributeAsync("data-blaze-theme", "dark");
        }
        else
        {
            await Assertions.Expect(page.Locator(".blaze-theme-root"))
                .ToHaveAttributeAsync("data-blaze-theme", "light");
        }

        // Wait for web-fonts to finish loading and the network to settle so glyph
        // metrics are final before we capture.
        await page.EvaluateAsync("async () => { if (document.fonts) { await document.fonts.ready; } }");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        return page;
    }

    private async Task AssertScreenshotAsync(ILocator target, string name, string theme, LocatorScreenshotOptions options)
    {
        var actual = await target.ScreenshotAsync(options);

        var baselineDir = BaselineDirectory();
        Directory.CreateDirectory(baselineDir);
        var baselinePath = Path.Combine(baselineDir, $"{name}-{theme}.png");
        var actualPath = Path.Combine(baselineDir, $"{name}-{theme}.actual.png");

        if (IsFlagSet("BLAZEUI_VISUAL_UPDATE"))
        {
            await File.WriteAllBytesAsync(baselinePath, actual);
            SafeDelete(actualPath);
            Output.WriteLine($"[visual] {name}-{theme}: baseline updated (BLAZEUI_VISUAL_UPDATE=1).");
            return;
        }

        if (!File.Exists(baselinePath))
        {
            Assert.False(IsFlagSet("BLAZEUI_VISUAL_STRICT"),
                $"No visual baseline for '{name}-{theme}' and BLAZEUI_VISUAL_STRICT=1. "
                + $"Generate baselines with BLAZEUI_VISUAL_UPDATE=1 and commit '{baselinePath}'.");

            await File.WriteAllBytesAsync(baselinePath, actual);
            SafeDelete(actualPath);
            Output.WriteLine($"[visual] {name}-{theme}: baseline bootstrapped at {baselinePath}.");
            return;
        }

        var baselineBytes = await File.ReadAllBytesAsync(baselinePath);

        // Fast path: identical bytes never need a decode.
        if (baselineBytes.AsSpan().SequenceEqual(actual))
        {
            SafeDelete(actualPath);
            return;
        }

        var (differingFraction, message) = ComparePng(baselineBytes, actual);
        if (differingFraction <= MaxDifferingFraction)
        {
            Output.WriteLine($"[visual] {name}-{theme}: within tolerance ({differingFraction:P4} differ). {message}");
            SafeDelete(actualPath);
            return;
        }

        await File.WriteAllBytesAsync(actualPath, actual);
        Assert.Fail($"Visual regression on '{name}-{theme}': {differingFraction:P4} of pixels differ "
            + $"(tolerance {MaxDifferingFraction:P4}). {message}{Environment.NewLine}"
            + $"Baseline: {baselinePath}{Environment.NewLine}Actual:   {actualPath}{Environment.NewLine}"
            + "Review the diff; if the change is intended re-record with BLAZEUI_VISUAL_UPDATE=1.");
    }

    /// <summary>
    /// Decodes two PNGs and returns the fraction of pixels that differ beyond the
    /// per-channel tolerance. A size mismatch returns 1.0 (a total difference).
    /// </summary>
    private static (double DifferingFraction, string Message) ComparePng(byte[] baseline, byte[] actual)
    {
        using var expected = Image.Load<Rgba32>(baseline);
        using var candidate = Image.Load<Rgba32>(actual);

        if (expected.Width != candidate.Width || expected.Height != candidate.Height)
        {
            return (1.0,
                $"Dimension mismatch: baseline {expected.Width}x{expected.Height} vs actual {candidate.Width}x{candidate.Height}.");
        }

        long differing = 0;
        for (var y = 0; y < expected.Height; y++)
        {
            for (var x = 0; x < expected.Width; x++)
            {
                var a = expected[x, y];
                var b = candidate[x, y];
                if (Math.Abs(a.R - b.R) > ChannelTolerance
                    || Math.Abs(a.G - b.G) > ChannelTolerance
                    || Math.Abs(a.B - b.B) > ChannelTolerance
                    || Math.Abs(a.A - b.A) > ChannelTolerance)
                {
                    differing++;
                }
            }
        }

        var total = (long)expected.Width * expected.Height;
        return ((double)differing / total, $"{differing} of {total} pixels differ (>{ChannelTolerance}/channel).");
    }

    private static void SafeDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup of the stale .actual.png; never fail a test on it.
        }
    }

    private static bool IsFlagSet(string name) => Environment.GetEnvironmentVariable(name) == "1";

    /// <summary>Locates <c>tests/BlazeUI.E2E.Tests/visual-baselines</c> in the source tree.</summary>
    private static string BaselineDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "BlazeUI.slnx")))
            {
                return Path.Combine(directory.FullName, "tests", "BlazeUI.E2E.Tests", "visual-baselines");
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate the repo root (BlazeUI.slnx) walking up from '{AppContext.BaseDirectory}'.");
    }
}
