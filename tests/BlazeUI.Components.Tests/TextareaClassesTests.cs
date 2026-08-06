using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class TextareaClassesTests
{
    [Fact]
    public void Build_Default_ComposesBaseAndSize()
        => Assert.Equal("blaze-textarea blaze-textarea--md", TextareaClasses.Build(Size.Medium, invalid: false));

    [Fact]
    public void Build_WhenInvalid_AppendsInvalidFlag()
        => Assert.Equal("blaze-textarea blaze-textarea--sm is-invalid", TextareaClasses.Build(Size.Small, invalid: true));

    [Fact]
    public void Build_AppendsAdditionalClasses()
        => Assert.Equal(
            "blaze-textarea blaze-textarea--lg extra",
            TextareaClasses.Build(Size.Large, invalid: false, additional: "  extra  "));

    [Theory]
    [InlineData(Size.Small, "sm")]
    [InlineData(Size.Medium, "md")]
    [InlineData(Size.Large, "lg")]
    public void SizeToken_MapsEverySize(Size size, string expected)
        => Assert.Equal(expected, TextareaClasses.SizeToken(size));
}
