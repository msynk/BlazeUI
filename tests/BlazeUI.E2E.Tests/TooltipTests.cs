using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class TooltipTests : E2ETestBase
{
    public TooltipTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableFact]
    public async Task Tooltip_opens_on_keyboard_focus_and_closes_on_escape()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/components/tooltip");
        var saveButton = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Save", Exact = true });
        var tooltip = page.Locator("[role='tooltip']");

        // Keyboard focus opens the tooltip immediately (no hover delay).
        await saveButton.FocusAsync();
        await Assertions.Expect(tooltip).ToBeVisibleAsync();
        await Assertions.Expect(tooltip).ToHaveTextAsync("Saves your changes to the server");

        // The focused trigger itself is linked to the bubble for screen
        // readers (aria-describedby is stamped on it while the tooltip is open).
        var tooltipId = await tooltip.GetAttributeAsync("id");
        await Assertions.Expect(saveButton).ToHaveAttributeAsync("aria-describedby", tooltipId!);

        // Escape dismisses it while focus stays on the trigger, and the
        // description link is removed again.
        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(tooltip).ToHaveCountAsync(0);
        await Assertions.Expect(saveButton).ToBeFocusedAsync();
        await Assertions.Expect(saveButton).Not.ToHaveAttributeAsync("aria-describedby", tooltipId!);
    }
}
