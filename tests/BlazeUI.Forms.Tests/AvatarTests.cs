using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Avatar from BlazeUI.Components.
public sealed class AvatarTests
{
    [Fact]
    public void Avatar_WithSrc_RendersImgWithAlt()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Avatar>(ps => ps
            .Add(a => a.Src, "/img/user.png")
            .Add(a => a.Alt, "Saleh"));

        var img = cut.Find("img.blaze-avatar");
        Assert.Equal("/img/user.png", img.GetAttribute("src"));
        Assert.Equal("Saleh", img.GetAttribute("alt"));
    }

    [Fact]
    public void Avatar_WithoutSrc_RendersInitials_AsLabelledImage()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Avatar>(ps => ps
            .Add(a => a.Initials, "SY")
            .Add(a => a.Alt, "Saleh"));

        var span = cut.Find("span.blaze-avatar");
        Assert.Equal("SY", span.TextContent);
        Assert.Equal("img", span.GetAttribute("role"));
        Assert.Equal("Saleh", span.GetAttribute("aria-label"));
        Assert.False(span.HasAttribute("aria-hidden"));
    }

    [Fact]
    public void Avatar_InitialsWithoutAlt_IsDecorative()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Avatar>(ps => ps.Add(a => a.Initials, "SY"));

        var span = cut.Find("span.blaze-avatar");
        Assert.False(span.HasAttribute("role"));
        Assert.Equal("true", span.GetAttribute("aria-hidden"));
    }

    [Theory]
    [InlineData(Size.Small, "blaze-avatar--sm")]
    [InlineData(Size.Medium, "blaze-avatar--md")]
    [InlineData(Size.Large, "blaze-avatar--lg")]
    public void Avatar_AppliesSizeModifier(Size size, string expected)
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Avatar>(ps => ps
            .Add(a => a.Initials, "SY")
            .Add(a => a.Size, size));

        Assert.Contains(expected, cut.Find(".blaze-avatar").GetAttribute("class"), StringComparison.Ordinal);
    }
}
