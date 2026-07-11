using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class ButtonClassesTests
{
    [Fact]
    public void Build_Defaults_ComposesBaseVariantAndSize()
    {
        var css = ButtonClasses.Build(ButtonVariant.Primary, Size.Medium, loading: false);

        Assert.Equal("blaze-btn blaze-btn--primary blaze-btn--md", css);
    }

    [Fact]
    public void Build_WhenLoading_AppendsLoadingFlag()
    {
        var css = ButtonClasses.Build(ButtonVariant.Secondary, Size.Small, loading: true);

        Assert.Equal("blaze-btn blaze-btn--secondary blaze-btn--sm is-loading", css);
    }

    [Fact]
    public void Build_TrimsAndAppendsAdditionalClasses()
    {
        var css = ButtonClasses.Build(ButtonVariant.Ghost, Size.Large, loading: false, additional: "  my-class  ");

        Assert.Equal("blaze-btn blaze-btn--ghost blaze-btn--lg my-class", css);
    }

    [Theory]
    [InlineData(ButtonVariant.Primary, "primary")]
    [InlineData(ButtonVariant.Secondary, "secondary")]
    [InlineData(ButtonVariant.Outline, "outline")]
    [InlineData(ButtonVariant.Ghost, "ghost")]
    [InlineData(ButtonVariant.Destructive, "destructive")]
    public void VariantToken_MapsEveryVariant(ButtonVariant variant, string expected)
        => Assert.Equal(expected, ButtonClasses.VariantToken(variant));

    [Theory]
    [InlineData(ButtonType.Button, "button")]
    [InlineData(ButtonType.Submit, "submit")]
    [InlineData(ButtonType.Reset, "reset")]
    public void HtmlType_MapsEveryType(ButtonType type, string expected)
        => Assert.Equal(expected, ButtonClasses.HtmlType(type));
}
