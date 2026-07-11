using BlazeUI.Motion;
using Xunit;

namespace BlazeUI.Motion.Tests;

public sealed class MotionClassesTests
{
    [Fact]
    public void Build_None_IsInertBaseOnly()
        => Assert.Equal("blaze-motion", MotionClasses.Build(MotionAnimation.None));

    [Fact]
    public void Build_Animation_AddsVariantClass()
        => Assert.Equal("blaze-motion blaze-motion--fade-in", MotionClasses.Build(MotionAnimation.FadeIn));

    [Fact]
    public void Build_AppendsAdditionalClasses()
        => Assert.Equal(
            "blaze-motion blaze-motion--scale-in extra",
            MotionClasses.Build(MotionAnimation.ScaleIn, "  extra  "));

    [Theory]
    [InlineData(MotionAnimation.None, "none")]
    [InlineData(MotionAnimation.FadeIn, "fade-in")]
    [InlineData(MotionAnimation.SlideUp, "slide-up")]
    [InlineData(MotionAnimation.SlideDown, "slide-down")]
    [InlineData(MotionAnimation.SlideLeft, "slide-left")]
    [InlineData(MotionAnimation.SlideRight, "slide-right")]
    [InlineData(MotionAnimation.ScaleIn, "scale-in")]
    public void Token_MapsEveryAnimation(MotionAnimation animation, string expected)
        => Assert.Equal(expected, MotionClasses.Token(animation));
}
