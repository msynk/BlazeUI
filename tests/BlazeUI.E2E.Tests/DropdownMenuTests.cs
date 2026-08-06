using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class DropdownMenuTests : E2ETestBase
{
    public DropdownMenuTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableFact]
    public async Task Menu_opens_arrows_move_focus_escape_closes_and_refocuses_trigger()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/components/dropdownmenu");
        var trigger = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Project options" });
        var menu = page.Locator("[role='menu']");

        // Click opens the menu and focuses the first item.
        await trigger.ClickAsync();
        await Assertions.Expect(menu).ToBeVisibleAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await WaitForFocusedMenuItemAsync(page, "Rename");

        // ArrowDown walks through the items (the disabled one stays focusable).
        await page.Keyboard.PressAsync("ArrowDown");
        await WaitForFocusedMenuItemAsync(page, "Duplicate");

        await page.Keyboard.PressAsync("ArrowDown");
        await WaitForFocusedMenuItemAsync(page, "Archive (coming soon)");

        await page.Keyboard.PressAsync("ArrowDown");
        await WaitForFocusedMenuItemAsync(page, "Delete project");

        // ...and wraps back around to the first item.
        await page.Keyboard.PressAsync("ArrowDown");
        await WaitForFocusedMenuItemAsync(page, "Rename");

        // Escape closes the menu and returns focus to the trigger.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(menu).ToHaveCountAsync(0);
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await WaitForConditionAsync(page,
            "() => document.activeElement !== null && document.activeElement.className.includes('blaze-menu__trigger')");
    }

    private static Task WaitForFocusedMenuItemAsync(IPage page, string text)
        => WaitForConditionAsync(page,
            "() => document.activeElement !== null"
            + " && document.activeElement.getAttribute('role') === 'menuitem'"
            + $" && document.activeElement.textContent.trim() === {System.Text.Json.JsonSerializer.Serialize(text)}");
}
