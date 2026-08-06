using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Breadcrumb/BreadcrumbItem pair from BlazeUI.Components.
public sealed class BreadcrumbTests
{
    private static RenderFragment Item(string text, string? href = null, bool current = false) => builder =>
    {
        builder.OpenComponent<BreadcrumbItem>(0);
        builder.AddComponentParameter(1, nameof(BreadcrumbItem.Href), href);
        builder.AddComponentParameter(2, nameof(BreadcrumbItem.Current), current);
        builder.AddComponentParameter(3, nameof(BreadcrumbItem.ChildContent),
            (RenderFragment)(b => b.AddContent(0, text)));
        builder.CloseComponent();
    };

    [Fact]
    public void Breadcrumb_RendersLabelledNav_WrappingOrderedList()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Home", "/")));

        var nav = cut.Find("nav.blaze-breadcrumb");
        Assert.Equal("Breadcrumb", nav.GetAttribute("aria-label"));
        Assert.NotNull(cut.Find("nav > ol.blaze-breadcrumb__list"));
    }

    [Fact]
    public void Breadcrumb_LabelIsLocalizable()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.Label, "Fil d'Ariane"));

        Assert.Equal("Fil d'Ariane", cut.Find("nav").GetAttribute("aria-label"));
    }

    [Fact]
    public void BreadcrumbItem_WithHref_RendersLink()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Home", "/")));

        var link = cut.Find("li a.blaze-breadcrumb-item__link");
        Assert.Equal("/", link.GetAttribute("href"));
        Assert.Equal("Home", link.TextContent);
    }

    [Fact]
    public void BreadcrumbItem_WithoutHref_Current_RendersCurrentPageText()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Settings", current: true)));

        var current = cut.Find("li span.blaze-breadcrumb-item__current");
        Assert.Equal("page", current.GetAttribute("aria-current"));
        Assert.Equal("Settings", current.TextContent);
        Assert.Empty(cut.FindAll("a"));
    }

    [Fact]
    public void BreadcrumbItem_WithoutHref_NotCurrent_HasNoAriaCurrent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Settings")));

        var text = cut.Find("li span.blaze-breadcrumb-item__current");
        Assert.False(text.HasAttribute("aria-current"));
        Assert.Empty(cut.FindAll("a"));
    }

    [Fact]
    public void BreadcrumbItem_CurrentWithHref_KeepsLink_AndMarksItCurrent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Docs", "/docs", current: true)));

        var link = cut.Find("li a.blaze-breadcrumb-item__link");
        Assert.Equal("/docs", link.GetAttribute("href"));
        Assert.Equal("page", link.GetAttribute("aria-current"));
    }

    [Fact]
    public void BreadcrumbItem_LinkNotCurrent_HasNoAriaCurrent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Home", "/")));

        Assert.False(cut.Find("li a.blaze-breadcrumb-item__link").HasAttribute("aria-current"));
    }

    [Fact]
    public void BreadcrumbItem_SeparatorIsAriaHidden()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Breadcrumb>(ps => ps.Add(b => b.ChildContent, Item("Home", "/")));

        Assert.Equal("true", cut.Find(".blaze-breadcrumb-item__separator").GetAttribute("aria-hidden"));
    }
}
