using BlazeUI.E2E.Tests.Infrastructure;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace BlazeUI.E2E.Tests;

public class SmokeTests : E2ETestBase
{
    public SmokeTests(PlaygroundFixture playground, PlaywrightFixture playwright, ITestOutputHelper output)
        : base(playground, playwright, output)
    {
    }

    [SkippableFact]
    public async Task Home_loads_and_shows_hero_and_ecosystem()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/");

        await Assertions.Expect(page.Locator("h1"))
            .ToContainTextAsync("The definitive application platform for Blazor");
        await Assertions.Expect(page.Locator(".ecosystem .card")).ToHaveCountAsync(12);
    }

    [SkippableFact]
    public async Task Components_index_shows_story_cards()
    {
        SkipUnlessAvailable();

        var page = await OpenPageAsync("/components");

        var cards = page.Locator(".grid .card");
        var count = await cards.CountAsync();
        Assert.True(count >= 20, $"Expected at least 20 component cards, found {count}.");

        // Cards link to the individual stories.
        await Assertions.Expect(page.Locator("a.card[href='components/dialog']")).ToBeVisibleAsync();
    }
}
