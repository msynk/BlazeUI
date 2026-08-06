using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class DialogTests : E2ETestBase
{
    public DialogTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableFact]
    public async Task Dialog_traps_focus_closes_on_escape_and_restores_focus_and_scroll()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/components/dialog");
        var trigger = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Open dialog" });
        var dialog = page.Locator("[role='dialog']");

        // Open: dialog appears in the overlay portal and focus moves inside.
        await trigger.ClickAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await WaitForConditionAsync(page,
            "() => document.activeElement !== null && document.activeElement.closest(\"[role='dialog']\") !== null");

        // Body scroll is locked while the dialog is open.
        await WaitForConditionAsync(page, "() => document.body.style.overflow === 'hidden'");

        // Focus trap: tab through every focusable element and one more wrap-
        // around step - focus must never leave the dialog.
        var focusableCount = await dialog.Locator(
            "a[href], button:not([disabled]), textarea:not([disabled]), "
            + "input:not([disabled]):not([type='hidden']), select:not([disabled]), "
            + "[tabindex]:not([tabindex='-1'])").CountAsync();
        Assert.True(focusableCount > 0, "The dialog should contain focusable elements.");

        for (var i = 0; i < focusableCount + 1; i++)
        {
            await page.Keyboard.PressAsync("Tab");
            var inside = await page.EvaluateAsync<bool>(
                "() => document.activeElement !== null && document.activeElement.closest(\"[role='dialog']\") !== null");
            Assert.True(inside, $"Focus escaped the dialog after Tab press #{i + 1}.");
        }

        // Escape: dialog closes, focus returns to the trigger, scroll unlocks.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(dialog).ToHaveCountAsync(0);
        await WaitForConditionAsync(page,
            "() => document.activeElement !== null && document.activeElement.textContent.trim() === 'Open dialog'");
        await WaitForConditionAsync(page, "() => document.body.style.overflow === ''");
    }
}
