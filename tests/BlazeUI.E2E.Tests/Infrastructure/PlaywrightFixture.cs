using Microsoft.Playwright;

namespace BlazeUI.E2E.Tests.Infrastructure;

/// <summary>
/// Creates a single headless chromium instance for the whole E2E collection.
/// Prefers the Playwright-managed chromium; when that is not installed it
/// falls back to a locally installed Chrome or Edge (both chromium). When no
/// browser can be launched at all, <see cref="UnavailableReason"/> is set
/// instead of throwing so every test can skip gracefully.
/// </summary>
public sealed class PlaywrightFixture : IAsyncLifetime
{
    // null = the Playwright-managed chromium download; the rest are the
    // chromium-based branded browsers Playwright can drive without a download.
    private static readonly string?[] Channels = [null, "chrome", "msedge"];

    private IPlaywright? _playwright;

    /// <summary>The shared headless chromium browser, or <see langword="null"/> when unavailable.</summary>
    public IBrowser? Browser { get; private set; }

    /// <summary>Why chromium is unavailable, or <see langword="null"/> when it launched fine.</summary>
    public string? UnavailableReason { get; private set; }

    public async Task InitializeAsync()
    {
        var failures = new List<string>();

        try
        {
            _playwright = await Playwright.CreateAsync();

            foreach (var channel in Channels)
            {
                try
                {
                    Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                    {
                        Headless = true,
                        Channel = channel,
                    });
                    return;
                }
                catch (PlaywrightException ex)
                {
                    failures.Add($"{channel ?? "chromium"}: {FirstLine(ex.Message)}");
                }
            }
        }
        catch (Exception ex) when (ex is PlaywrightException or TimeoutException or IOException or InvalidOperationException)
        {
            failures.Add(FirstLine(ex.Message));
        }

        UnavailableReason =
            "No chromium browser is available - run `pwsh bin/Debug/net10.0/playwright.ps1 install chromium` "
            + "from tests/BlazeUI.E2E.Tests (or install Chrome/Edge) to enable E2E tests. "
            + string.Join("; ", failures);
        _playwright?.Dispose();
        _playwright = null;
    }

    private static string FirstLine(string message)
    {
        var newline = message.IndexOf('\n', StringComparison.Ordinal);
        return newline < 0 ? message : message[..newline].TrimEnd('\r');
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }
}
