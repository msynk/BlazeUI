using BlazeUI.Motion;
using Bunit;
using Xunit;

namespace BlazeUI.Motion.Tests;

public sealed class MotionRenderTests
{
    [Fact]
    public void Renders_Wrapper_WithAnimationClass_AndDurationCustomProperty()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Motion>(ps => ps
            .Add(p => p.Animate, MotionAnimation.SlideUp)
            .Add(p => p.DurationMs, 250)
            .Add(p => p.DelayMs, 40)
            .AddChildContent("<span>hello</span>"));

        var root = cut.Find("div.blaze-motion");
        Assert.Contains("blaze-motion--slide-up", root.GetAttribute("class"));

        var style = root.GetAttribute("style");
        Assert.Contains("--blaze-motion-duration:250ms", style);
        Assert.Contains("--blaze-motion-delay:40ms", style);
        Assert.Contains("hello", root.InnerHtml);
    }

    [Fact]
    public void None_RendersInertWrapper_WithoutVariantClass()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Motion>(ps => ps
            .Add(p => p.Animate, MotionAnimation.None)
            .AddChildContent("x"));

        var css = cut.Find("div.blaze-motion").GetAttribute("class");
        Assert.DoesNotContain("blaze-motion--", css);
    }
}
