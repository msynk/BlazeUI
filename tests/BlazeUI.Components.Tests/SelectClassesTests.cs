using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class SelectClassesTests
{
    [Fact]
    public void Build_Default_ComposesBaseAndSize()
        => Assert.Equal("blaze-select blaze-select--md", SelectClasses.Build(Size.Medium, invalid: false));

    [Fact]
    public void Build_WhenInvalid_AppendsInvalidFlag()
        => Assert.Equal("blaze-select blaze-select--lg is-invalid", SelectClasses.Build(Size.Large, invalid: true));

    [Fact]
    public void Build_AppendsAdditionalClasses()
        => Assert.Equal(
            "blaze-select blaze-select--sm extra",
            SelectClasses.Build(Size.Small, invalid: false, additional: "  extra  "));
}
