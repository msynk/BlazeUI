using BlazeUI.Components;
using BlazeUI.Icons;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Sidebar navigation trio.
public sealed class SidebarTests
{
    [Fact]
    public void Sidebar_RendersNavLandmark_WithLabel()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Sidebar>(ps => ps
            .Add(s => s.Label, "Main")
            .AddChildContent<SidebarItem>(ip => ip
                .Add(i => i.Href, "/")
                .Add(i => i.Label, "Home")));

        var nav = cut.Find("nav.blaze-sidebar");
        Assert.Equal("Main", nav.GetAttribute("aria-label"));
        Assert.Equal("false", nav.GetAttribute("data-collapsed"));
        // The built-in collapse toggle is present and reports the expanded state.
        Assert.Equal("true", cut.Find(".blaze-sidebar__toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Sidebar_Collapsed_SetsClassAndAria()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Sidebar>(ps => ps
            .Add(s => s.Collapsed, true)
            .Add(s => s.Label, "Main")
            .AddChildContent<SidebarItem>(ip => ip.Add(i => i.Label, "Home").Add(i => i.Href, "/")));

        var nav = cut.Find("nav.blaze-sidebar");
        Assert.Contains("is-collapsed", nav.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("true", nav.GetAttribute("data-collapsed"));
        Assert.Equal("false", cut.Find(".blaze-sidebar__toggle").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Sidebar_ToggleButton_RequestsCollapsedChange()
    {
        using var ctx = new BunitContext();
        var collapsed = false;

        var cut = ctx.Render<Sidebar>(ps => ps
            .Add(s => s.Collapsed, false)
            .Add(s => s.CollapsedChanged, EventCallback.Factory.Create<bool>(this, v => collapsed = v))
            .AddChildContent<SidebarItem>(ip => ip.Add(i => i.Label, "Home").Add(i => i.Href, "/")));

        cut.Find(".blaze-sidebar__toggle").Click();

        Assert.True(collapsed);
    }

    [Fact]
    public void Sidebar_NotCollapsible_HasNoToggle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Sidebar>(ps => ps
            .Add(s => s.Collapsible, false)
            .AddChildContent<SidebarItem>(ip => ip.Add(i => i.Label, "Home").Add(i => i.Href, "/")));

        Assert.Empty(cut.FindAll(".blaze-sidebar__toggle"));
    }

    [Fact]
    public void SidebarItem_Active_RendersLinkWithAriaCurrent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<SidebarItem>(ps => ps
            .Add(i => i.Href, "/dashboard")
            .Add(i => i.Label, "Dashboard")
            .Add(i => i.Icon, IconNames.Home)
            .Add(i => i.Active, true));

        var link = cut.Find("a.blaze-sidebar-item");
        Assert.Equal("page", link.GetAttribute("aria-current"));
        Assert.Equal("/dashboard", link.GetAttribute("href"));
        Assert.Contains("is-active", link.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("Dashboard", link.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SidebarItem_Disabled_RendersInertSpan()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<SidebarItem>(ps => ps
            .Add(i => i.Href, "/x")
            .Add(i => i.Label, "Unavailable")
            .Add(i => i.Disabled, true));

        Assert.Empty(cut.FindAll("a"));
        var span = cut.Find("span.blaze-sidebar-item");
        Assert.Equal("true", span.GetAttribute("aria-disabled"));
        Assert.Contains("is-disabled", span.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void SidebarItem_Collapsed_KeepsLabelInDom_ButVisuallyHidden()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Sidebar>(ps => ps
            .Add(s => s.Collapsed, true)
            .AddChildContent<SidebarItem>(ip => ip
                .Add(i => i.Href, "/")
                .Add(i => i.Icon, IconNames.Home)
                .Add(i => i.Label, "Home")));

        var label = cut.Find(".blaze-sidebar-item__label");
        // Still readable by screen readers (in the DOM) but visually hidden.
        Assert.Contains("blaze-visually-hidden", label.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("Home", label.TextContent.Trim());
        // A hover tooltip surfaces the label while collapsed.
        Assert.Equal("Home", cut.Find("a.blaze-sidebar-item").GetAttribute("title"));
    }

    [Fact]
    public void SidebarGroup_WiresDisclosureAria()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<SidebarGroup>(ps => ps
            .Add(g => g.Label, "Workspace")
            .Add(g => g.Open, false)
            .AddChildContent<SidebarItem>(ip => ip.Add(i => i.Label, "Team").Add(i => i.Href, "/team")));

        var trigger = cut.Find("button.blaze-sidebar-group__trigger");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        var region = cut.Find("[role=region]");
        Assert.Equal(trigger.GetAttribute("aria-controls"), region.GetAttribute("id"));
        Assert.Equal(trigger.GetAttribute("id"), region.GetAttribute("aria-labelledby"));
        Assert.True(region.HasAttribute("inert"));
    }

    [Fact]
    public void SidebarGroup_UsesDeterministicCounterIds_NotGuids()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Sidebar>(ps => ps
            .AddChildContent<SidebarGroup>(g => g
                .Add(x => x.Label, "A")
                .AddChildContent<SidebarItem>(i => i.Add(y => y.Label, "a").Add(y => y.Href, "/a")))
            .AddChildContent<SidebarGroup>(g => g
                .Add(x => x.Label, "B")
                .AddChildContent<SidebarItem>(i => i.Add(y => y.Label, "b").Add(y => y.Href, "/b"))));

        var ids = cut.FindAll("button.blaze-sidebar-group__trigger")
            .Select(t => t.GetAttribute("id")!)
            .ToArray();

        Assert.Equal(2, ids.Length);
        Assert.NotEqual(ids[0], ids[1]);
        // Prerender-stable: the suffix is a numeric counter, not a random hex Guid.
        Assert.All(ids, id =>
        {
            // Ids look like "blaze-sidebar-group-<counter>-trigger".
            Assert.StartsWith("blaze-sidebar-group-", id, StringComparison.Ordinal);
            Assert.EndsWith("-trigger", id, StringComparison.Ordinal);
            var counter = id["blaze-sidebar-group-".Length..^"-trigger".Length];
            Assert.True(long.TryParse(counter, out _));
        });
    }

    [Fact]
    public void SidebarGroup_TriggerClick_RequestsOpen()
    {
        using var ctx = new BunitContext();
        var open = false;

        var cut = ctx.Render<SidebarGroup>(ps => ps
            .Add(g => g.Label, "Workspace")
            .Add(g => g.Open, false)
            .Add(g => g.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .AddChildContent<SidebarItem>(ip => ip.Add(i => i.Label, "Team").Add(i => i.Href, "/team")));

        cut.Find("button.blaze-sidebar-group__trigger").Click();

        Assert.True(open);
    }
}
