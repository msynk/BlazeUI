using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class ThemeTests : E2ETestBase
{
    public ThemeTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableFact]
    public async Task Theme_switcher_changes_attribute_and_persists_across_reload()
    {
        SkipUnlessAvailable();

        // OpenPageAsync's interactivity probe already selected "Light".
        var page = await OpenPageAsync("/");
        var root = page.Locator(".blaze-theme-root");
        await Assertions.Expect(root).ToHaveAttributeAsync("data-blaze-theme", "light");

        // Switch to Dark: the attribute flips and the choice is persisted.
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Dark", Exact = true }).ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-blaze-theme", "dark");
        await WaitForConditionAsync(page, "() => localStorage.getItem('blaze-theme') === 'dark'");

        // Switch to HighContrast as well.
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "HighContrast", Exact = true }).ClickAsync();
        await Assertions.Expect(root).ToHaveAttributeAsync("data-blaze-theme", "high-contrast");
        await WaitForConditionAsync(page, "() => localStorage.getItem('blaze-theme') === 'high-contrast'");

        // Reload: the persisted theme is restored once the circuit reconnects.
        await page.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.NetworkIdle });
        await Assertions.Expect(page.Locator(".blaze-theme-root[data-blaze-theme='high-contrast']"))
            .ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
    }
}
