using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Skeleton placeholder from BlazeUI.Components.
public sealed class SkeletonTests
{
    [Fact]
    public void Skeleton_IsHiddenFromAssistiveTech()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Skeleton>();

        Assert.Equal("true", cut.Find(".blaze-skeleton").GetAttribute("aria-hidden"));
    }

    [Fact]
    public void Skeleton_AppliesWidthAndHeight()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Skeleton>(ps => ps
            .Add(s => s.Width, "120px")
            .Add(s => s.Height, "1rem"));

        var style = cut.Find(".blaze-skeleton").GetAttribute("style");
        Assert.Contains("width: 120px;", style, StringComparison.Ordinal);
        Assert.Contains("height: 1rem;", style, StringComparison.Ordinal);
    }

    [Fact]
    public void Skeleton_WithoutDimensions_HasNoStyle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Skeleton>();

        Assert.False(cut.Find(".blaze-skeleton").HasAttribute("style"));
    }

    [Fact]
    public void Skeleton_Rounded_RendersCircleModifier()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Skeleton>(ps => ps.Add(s => s.Rounded, true));

        Assert.Contains("blaze-skeleton--circle", cut.Find(".blaze-skeleton").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Skeleton_AppendsCustomClass()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Skeleton>(ps => ps.Add(s => s.Class, "my-skeleton"));

        Assert.Contains("my-skeleton", cut.Find(".blaze-skeleton").GetAttribute("class"), StringComparison.Ordinal);
    }
}
