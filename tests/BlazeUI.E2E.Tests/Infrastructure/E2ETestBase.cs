using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests.Infrastructure;

/// <summary>
/// Base class for E2E tests. Provides skip-if-unavailable guards, per-test
/// browser contexts (fresh localStorage each time) and a deterministic wait
/// for Blazor Server interactivity.
/// </summary>
[Collection(E2ECollectionDefinition.Name)]
public abstract class E2ETestBase : IAsyncLifetime
{
    private readonly List<IBrowserContext> _contexts = [];

    protected E2ETestBase(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
    {
        Playground = playground;
        Playwright = playwright;
        Output = output;
    }

    protected PlaygroundFixture Playground { get; }

    protected PlaywrightFixture Playwright { get; }

    protected ITestOutputHelper Output { get; }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }
    }

    /// <summary>Skips the current test when chromium or the Playground app is unavailable.</summary>
    protected void SkipUnlessAvailable()
    {
        Skip.If(Playwright.UnavailableReason is not null, Playwright.UnavailableReason);
        Skip.If(Playground.StartupError is not null, Playground.StartupError);
    }

    /// <summary>
    /// Opens <paramref name="path"/> in a fresh browser context and optionally
    /// waits until the Blazor Server circuit is interactive. Callers may pass
    /// <paramref name="contextOptions"/> to pin viewport, device scale factor,
    /// reduced motion, etc. (used by the visual-regression suite); the base URL
    /// and a default light color scheme are always applied.
    /// </summary>
    protected async Task<IPage> OpenPageAsync(
        string path,
        bool waitForInteractivity = true,
        BrowserNewContextOptions? contextOptions = null)
    {
        contextOptions ??= new BrowserNewContextOptions();
        contextOptions.BaseURL = Playground.BaseUrl;
        contextOptions.ColorScheme ??= ColorScheme.Light;

        var context = await Playwright.Browser!.NewContextAsync(contextOptions);
        _contexts.Add(context);

        var page = await context.NewPageAsync();
        await page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

        if (waitForInteractivity)
        {
            await WaitForInteractivityAsync(page);
        }

        return page;
    }

    /// <summary>
    /// Waits until the circuit responds to real UI events. Prerendered markup
    /// is identical to the interactive one, so the only reliable signal is an
    /// element that *reacts*: clicking the "Light" theme button in the layout
    /// must stamp <c>data-blaze-theme="light"</c> on the theme root.
    /// </summary>
    protected static async Task WaitForInteractivityAsync(IPage page)
    {
        var lightButton = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Light", Exact = true });
        var themedRoot = page.Locator(".blaze-theme-root[data-blaze-theme='light']");

        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        while (true)
        {
            await lightButton.ClickAsync();
            try
            {
                await themedRoot.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Attached,
                    Timeout = 500,
                });
                return;
            }
            catch (TimeoutException) when (DateTime.UtcNow < deadline)
            {
                // Circuit not connected yet - retry the probe click.
            }
        }
    }

    /// <summary>Polls until <paramref name="expression"/> (a JS predicate) is truthy.</summary>
    protected static async Task WaitForConditionAsync(IPage page, string expression)
        => await page.WaitForFunctionAsync(expression);
}
