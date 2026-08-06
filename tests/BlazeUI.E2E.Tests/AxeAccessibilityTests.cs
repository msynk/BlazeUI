using BlazeUI.E2E.Tests.Infrastructure;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class AxeAccessibilityTests : E2ETestBase
{
    public AxeAccessibilityTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableTheory]
    [InlineData("/components/button")]
    [InlineData("/components/input")]
    [InlineData("/components/selection")]
    [InlineData("/components/tabs")]
    [InlineData("/components/accordion")]
    [InlineData("/components/datagrid")]
    [InlineData("/components/switch")]
    [InlineData("/components/radiogroup")]
    [InlineData("/components/progress")]
    [InlineData("/components/breadcrumb")]
    [InlineData("/components/dropdownmenu")]
    public async Task Story_page_has_no_critical_or_serious_axe_violations(string route)
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync(route);
        await AssertNoBlockingViolationsAsync(page, route);
    }

    [SkippableFact]
    public async Task Dialog_story_with_open_dialog_has_no_critical_or_serious_axe_violations()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/components/dialog");
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Open dialog" }).ClickAsync();
        await Assertions.Expect(page.Locator("[role='dialog']")).ToBeVisibleAsync();
        await WaitForConditionAsync(page,
            "() => document.activeElement !== null && document.activeElement.closest(\"[role='dialog']\") !== null");

        await AssertNoBlockingViolationsAsync(page, "/components/dialog (dialog open)");
    }

    private async Task AssertNoBlockingViolationsAsync(IPage page, string route)
    {
        var results = await page.RunAxe();

        var blocking = new List<string>();
        foreach (var violation in results.Violations)
        {
            var description = Describe(violation);
            if (violation.Impact is "critical" or "serious")
            {
                blocking.Add(description);
            }
            else
            {
                Output.WriteLine($"[{route}] non-blocking axe violation: {description}");
            }
        }

        Assert.True(blocking.Count == 0,
            $"axe found blocking violations on {route}:{Environment.NewLine}{string.Join(Environment.NewLine, blocking)}");
    }

    private static string Describe(AxeResultItem violation)
    {
        var nodes = violation.Nodes
            .Take(3)
            .Select(n => n.Html)
            .ToArray();
        return $"[{violation.Impact}] {violation.Id}: {violation.Help} ({violation.HelpUrl}) "
            + $"on {violation.Nodes.Length} node(s), e.g. {string.Join(" | ", nodes)}";
    }
}
