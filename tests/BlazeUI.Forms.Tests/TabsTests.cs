using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class TabsTests
{
    // FocusAsync (roving tabindex) needs JS; loose mode makes it a no-op in tests.
    private static TestContext CreateContext()
    {
        var ctx = new TestContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Tabs> RenderTabs(TestContext ctx) =>
        ctx.RenderComponent<Tabs>(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Two").AddChildContent("Panel two"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Three").Add(x => x.Disabled, true).AddChildContent("Panel three")));

    [Fact]
    public void RegistersTabs_FirstActive_ShowsFirstPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal(3, tabs.Count);
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Equal("0", tabs[0].GetAttribute("tabindex"));
        Assert.Equal("-1", tabs[1].GetAttribute("tabindex"));
        Assert.Contains("Panel one", cut.Find("[role=tabpanel]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ClickingTab_ActivatesIt_AndSwapsPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        cut.FindAll("[role=tab]")[1].Click();

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal("true", tabs[1].GetAttribute("aria-selected"));
        Assert.Contains("Panel two", cut.Find("[role=tabpanel]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void ArrowRight_MovesSelection()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        cut.Find("[role=tablist]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal("true", cut.FindAll("[role=tab]")[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void ArrowNavigation_SkipsDisabledTab_AndWraps()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        // From tab 0: right -> 1, right -> would be disabled 2, so it wraps to 0.
        var tablist = cut.Find("[role=tablist]");
        tablist.KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }); // -> 1
        tablist.KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }); // skip disabled 2 -> wrap 0

        Assert.Equal("true", cut.FindAll("[role=tab]")[0].GetAttribute("aria-selected"));
    }

    [Fact]
    public void End_SelectsLastEnabledTab()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        cut.Find("[role=tablist]").KeyDown(new KeyboardEventArgs { Key = "End" });

        // Tab 2 is disabled, so End lands on tab 1.
        Assert.Equal("true", cut.FindAll("[role=tab]")[1].GetAttribute("aria-selected"));
    }
}
