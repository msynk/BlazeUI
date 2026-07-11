using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class InputClassesTests
{
    [Fact]
    public void Build_Default_ComposesBaseAndSize()
        => Assert.Equal("blaze-input blaze-input--md", InputClasses.Build(Size.Medium, invalid: false));

    [Fact]
    public void Build_WhenInvalid_AppendsInvalidFlag()
        => Assert.Equal("blaze-input blaze-input--sm is-invalid", InputClasses.Build(Size.Small, invalid: true));

    [Fact]
    public void Build_AppendsAdditionalClasses()
        => Assert.Equal(
            "blaze-input blaze-input--lg extra",
            InputClasses.Build(Size.Large, invalid: false, additional: "  extra  "));

    [Theory]
    [InlineData(InputType.Text, "text")]
    [InlineData(InputType.Email, "email")]
    [InlineData(InputType.Password, "password")]
    [InlineData(InputType.Number, "number")]
    [InlineData(InputType.Search, "search")]
    [InlineData(InputType.Tel, "tel")]
    [InlineData(InputType.Url, "url")]
    public void HtmlType_MapsEveryType(InputType type, string expected)
        => Assert.Equal(expected, InputClasses.HtmlType(type));

    [Theory]
    [InlineData(Size.Small, "sm")]
    [InlineData(Size.Medium, "md")]
    [InlineData(Size.Large, "lg")]
    public void SizeToken_MapsEverySize(Size size, string expected)
        => Assert.Equal(expected, InputClasses.SizeToken(size));
}
