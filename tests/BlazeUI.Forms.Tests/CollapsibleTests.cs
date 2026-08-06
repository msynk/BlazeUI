using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Collapsible disclosure.
public sealed class CollapsibleTests
{
    [Fact]
    public void Collapsible_Closed_TriggerWiresAriaAndRegionIsInert()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Title, "Details")
            .AddChildContent("Body"));

        var trigger = cut.Find("button.blaze-collapsible__trigger");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        var region = cut.Find("[role=region]");
        Assert.Equal(trigger.GetAttribute("aria-controls"), region.GetAttribute("id"));
        Assert.Equal(trigger.GetAttribute("id"), region.GetAttribute("aria-labelledby"));
        Assert.True(region.HasAttribute("inert"));
    }

    [Fact]
    public void Collapsible_Open_ExpandedAndNotInert()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Open, true)
            .Add(c => c.Title, "Details")
            .AddChildContent("Body"));

        Assert.Equal("true", cut.Find("button").GetAttribute("aria-expanded"));

        var region = cut.Find("[role=region]");
        Assert.False(region.HasAttribute("inert"));
        Assert.Contains("is-open", region.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Collapsible_Click_TogglesOpen()
    {
        using var ctx = new BunitContext();
        var open = false;

        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Open, open)
            .Add(c => c.Title, "Details")
            .Add(c => c.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .AddChildContent("Body"));

        cut.Find("button").Click();
        Assert.True(open);
    }

    [Fact]
    public void Collapsible_Disabled_DoesNotToggle()
    {
        using var ctx = new BunitContext();
        var changed = false;

        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Disabled, true)
            .Add(c => c.Title, "Details")
            .Add(c => c.OpenChanged, EventCallback.Factory.Create<bool>(this, _ => changed = true))
            .AddChildContent("Body"));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));

        button.Click();
        Assert.False(changed);
    }

    [Fact]
    public void Collapsible_TriggerContent_OverridesTitle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.TriggerContent, b => b.AddMarkupContent(0, "<span class=\"custom-trigger\">Open me</span>"))
            .AddChildContent("Body"));

        Assert.NotNull(cut.Find(".custom-trigger"));
        Assert.Empty(cut.FindAll(".blaze-collapsible__chevron"));
    }
}
