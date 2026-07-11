using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class BadgeClassesTests
{
    [Fact]
    public void Build_Default_ComposesBaseAndVariant()
        => Assert.Equal("blaze-badge blaze-badge--neutral", BadgeClasses.Build(BadgeVariant.Neutral));

    [Fact]
    public void Build_AppendsAdditionalClasses()
        => Assert.Equal(
            "blaze-badge blaze-badge--success pill",
            BadgeClasses.Build(BadgeVariant.Success, "  pill  "));

    [Theory]
    [InlineData(BadgeVariant.Neutral, "neutral")]
    [InlineData(BadgeVariant.Accent, "accent")]
    [InlineData(BadgeVariant.Success, "success")]
    [InlineData(BadgeVariant.Warning, "warning")]
    [InlineData(BadgeVariant.Danger, "danger")]
    public void VariantToken_MapsEveryVariant(BadgeVariant variant, string expected)
        => Assert.Equal(expected, BadgeClasses.VariantToken(variant));
}
