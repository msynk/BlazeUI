using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class TabsTests
{
    // Keyed fragment so dynamic add/remove preserves surviving Tab instances
    // (mirrors how a consumer renders tabs from a changing list with @key).
    private static RenderFragment KeyedTabs(params string[] titles) => builder =>
    {
        foreach (var title in titles)
        {
            builder.OpenComponent<Tab>(0);
            builder.SetKey(title);
            builder.AddComponentParameter(1, nameof(Tab.Title), title);
            builder.AddComponentParameter(2, nameof(Tab.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "Panel " + title)));
            builder.CloseComponent();
        }
    };

    // FocusAsync (roving tabindex) needs JS; loose mode makes it a no-op in tests.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Tabs> RenderTabs(BunitContext ctx) =>
        ctx.Render<Tabs>(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Two").AddChildContent("Panel two"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Three").Add(x => x.Disabled, true).AddChildContent("Panel three")));

    private static AngleSharp.Dom.IElement VisiblePanel(IRenderedComponent<Tabs> cut)
        => Assert.Single(cut.FindAll("[role=tabpanel]"), p => !p.HasAttribute("hidden"));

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
        Assert.Contains("Panel one", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void AllPanels_AreRendered_InactiveOnesHidden()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        var panels = cut.FindAll("[role=tabpanel]");
        Assert.Equal(3, panels.Count);
        Assert.False(panels[0].HasAttribute("hidden"));
        Assert.True(panels[1].HasAttribute("hidden"));
        Assert.True(panels[2].HasAttribute("hidden"));
        Assert.All(panels, p => Assert.Equal("0", p.GetAttribute("tabindex")));
    }

    [Fact]
    public void EveryTab_AriaControls_PointsToAnExistingPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        var panelIds = cut.FindAll("[role=tabpanel]").Select(p => p.GetAttribute("id")).ToArray();
        var tabs = cut.FindAll("[role=tab]");
        Assert.All(tabs, tab =>
        {
            var controls = tab.GetAttribute("aria-controls");
            Assert.Contains(controls, panelIds);
            var panel = cut.Find($"[id='{controls}']");
            Assert.Equal(tab.GetAttribute("id"), panel.GetAttribute("aria-labelledby"));
        });
    }

    [Fact]
    public void ClickingTab_ActivatesIt_AndSwapsPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderTabs(ctx);

        cut.FindAll("[role=tab]")[1].Click();

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal("true", tabs[1].GetAttribute("aria-selected"));
        Assert.Contains("Panel two", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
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

    [Fact]
    public void RemovingTab_UnregistersIt_FromTheStrip()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Two").AddChildContent("Panel two")));

        cut.Render(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one")));

        Assert.Single(cut.FindAll("[role=tab]"));
        Assert.Single(cut.FindAll("[role=tabpanel]"));
    }

    [Fact]
    public void RemovingActiveTab_FallsBackToLastRemaining()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Two").AddChildContent("Panel two")));

        cut.FindAll("[role=tab]")[1].Click(); // activate the tab about to disappear

        cut.Render(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "One").AddChildContent("Panel one")));

        var tab = Assert.Single(cut.FindAll("[role=tab]"));
        Assert.Equal("true", tab.GetAttribute("aria-selected"));
        Assert.Contains("Panel one", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void RemovingTabBeforeActive_KeepsTheActiveTabSelected()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "B", "C")));

        cut.FindAll("[role=tab]")[1].Click(); // activate B

        cut.Render(ps => ps.Add(t => t.ChildContent, KeyedTabs("B", "C"))); // remove A

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal(2, tabs.Count);
        Assert.Equal("B", tabs[0].TextContent.Trim());
        Assert.Equal("true", tabs[0].GetAttribute("aria-selected"));
        Assert.Contains("Panel B", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void KeyboardNavigation_AfterRemovingATab_StillFocuses_WithoutThrowing()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "B", "C")));

        cut.Render(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "C"))); // remove B

        // Moving selection focuses the surviving tab's element reference; with
        // index-based ref arrays this threw because surviving slots were reset
        // to default(ElementReference) on the rebuild.
        cut.Find("[role=tablist]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal("true", cut.FindAll("[role=tab]")[1].GetAttribute("aria-selected"));
        Assert.Contains("Panel C", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void KeyboardNavigation_AfterAddingATab_FocusesTheNewTab()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "B")));

        cut.Render(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "B", "C"))); // add C

        cut.Find("[role=tablist]").KeyDown(new KeyboardEventArgs { Key = "End" });

        Assert.Equal("true", cut.FindAll("[role=tab]")[2].GetAttribute("aria-selected"));
        Assert.Contains("Panel C", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void RemovingActiveTab_ActivatesTheTabAtItsPosition()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Tabs>(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "B", "C")));

        cut.FindAll("[role=tab]")[1].Click(); // activate B

        cut.Render(ps => ps.Add(t => t.ChildContent, KeyedTabs("A", "C"))); // remove active B

        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal("true", tabs[1].GetAttribute("aria-selected")); // C took B's slot
        Assert.Contains("Panel C", VisiblePanel(cut).TextContent, StringComparison.Ordinal);
    }
}
