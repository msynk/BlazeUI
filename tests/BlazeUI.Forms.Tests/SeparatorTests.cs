using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Separator from BlazeUI.Components.
public sealed class SeparatorTests
{
    [Fact]
    public void Separator_Default_IsDecorativeHorizontal()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Separator>();

        var separator = cut.Find(".blaze-separator");
        Assert.Equal("none", separator.GetAttribute("role"));
        Assert.False(separator.HasAttribute("aria-orientation"));
        Assert.Contains("blaze-separator--horizontal", separator.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Separator_Semantic_RendersSeparatorRole_WithOrientation()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Separator>(ps => ps.Add(s => s.Decorative, false));

        var separator = cut.Find(".blaze-separator");
        Assert.Equal("separator", separator.GetAttribute("role"));
        Assert.Equal("horizontal", separator.GetAttribute("aria-orientation"));
    }

    [Fact]
    public void Separator_Vertical_RendersOrientationModifier_AndAria()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Separator>(ps => ps
            .Add(s => s.Orientation, Orientation.Vertical)
            .Add(s => s.Decorative, false));

        var separator = cut.Find(".blaze-separator");
        Assert.Contains("blaze-separator--vertical", separator.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("vertical", separator.GetAttribute("aria-orientation"));
    }

    [Fact]
    public void Separator_AppendsCustomClass()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Separator>(ps => ps.Add(s => s.Class, "my-rule"));

        Assert.Contains("my-rule", cut.Find(".blaze-separator").GetAttribute("class"), StringComparison.Ordinal);
    }
}
