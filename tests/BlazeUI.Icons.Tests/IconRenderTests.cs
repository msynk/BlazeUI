using BlazeUI.Icons;
using Bunit;
using Xunit;

namespace BlazeUI.Icons.Tests;

public sealed class IconRenderTests
{
    [Fact]
    public void Renders_Svg_WithCurrentColor_AndDecorativeByDefault()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Icon>(ps => ps.Add(p => p.Name, IconNames.Check));

        var svg = cut.Find("svg.blaze-icon");
        Assert.Equal("currentColor", svg.GetAttribute("stroke"));
        Assert.Equal("1em", svg.GetAttribute("width"));
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.False(svg.HasAttribute("role"));
        Assert.Contains("<path", svg.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void WithTitle_IsExposedAsImage()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Icon>(ps => ps
            .Add(p => p.Name, IconNames.User)
            .Add(p => p.Title, "Account"));

        var svg = cut.Find("svg.blaze-icon");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal("Account", svg.GetAttribute("aria-label"));
        Assert.False(svg.HasAttribute("aria-hidden"));
        Assert.Equal("Account", cut.Find("title").TextContent);
    }

    [Fact]
    public void NewlyAddedIcon_RendersDrawableContent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Icon>(ps => ps.Add(p => p.Name, IconNames.Settings));

        var svg = cut.Find("svg.blaze-icon");
        Assert.Contains("<path", svg.InnerHtml, StringComparison.Ordinal);
        Assert.Contains("<circle", svg.InnerHtml, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownName_RendersEmptySvg_WithoutThrowing()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Icon>(ps => ps.Add(p => p.Name, "does-not-exist"));

        var svg = cut.Find("svg.blaze-icon");
        Assert.DoesNotContain("<path", svg.InnerHtml, StringComparison.Ordinal);
    }
}
