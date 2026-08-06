using System.Text.Json;
using BlazeUI.CodeGen;
using Xunit;

namespace BlazeUI.CodeGen.Tests;

public sealed class ComponentCatalogTests
{
    [Fact]
    public void Catalog_IsNonEmpty_AndWellFormed()
    {
        Assert.NotEmpty(ComponentCatalog.Components);

        foreach (var component in ComponentCatalog.Components)
        {
            Assert.False(string.IsNullOrWhiteSpace(component.Name), "Name required");
            Assert.False(string.IsNullOrWhiteSpace(component.Category), $"Category required for {component.Name}");
            Assert.False(string.IsNullOrWhiteSpace(component.Description), $"Description required for {component.Name}");
            Assert.NotNull(component.Parameters);

            foreach (var parameter in component.Parameters)
            {
                Assert.False(string.IsNullOrWhiteSpace(parameter.Name), $"Param name required in {component.Name}");
                Assert.False(string.IsNullOrWhiteSpace(parameter.Type), $"Param type required in {component.Name}.{parameter.Name}");
            }
        }
    }

    [Fact]
    public void ComponentNames_AreUnique()
    {
        var names = ComponentCatalog.Components.Select(c => c.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [InlineData("Switch")]
    [InlineData("RadioGroup")]
    [InlineData("Progress")]
    [InlineData("Skeleton")]
    [InlineData("Avatar")]
    [InlineData("Kbd")]
    [InlineData("Separator")]
    [InlineData("Breadcrumb")]
    [InlineData("Textarea")]
    public void Catalog_ContainsNewComponents(string name)
        => Assert.NotNull(ComponentCatalog.Find(name));

    [Fact]
    public void Find_IsCaseInsensitive_AndReturnsNullForUnknown()
    {
        Assert.NotNull(ComponentCatalog.Find("button"));
        Assert.NotNull(ComponentCatalog.Find("BUTTON"));
        Assert.Null(ComponentCatalog.Find("not-a-component"));
    }

    [Fact]
    public void ToJson_IsValid_CamelCased_AndContainsComponents()
    {
        var json = ComponentCatalog.ToJson();

        using var document = JsonDocument.Parse(json); // throws if invalid
        var root = document.RootElement;

        Assert.Equal(ComponentCatalog.Version, root.GetProperty("version").GetString());
        var components = root.GetProperty("components");
        Assert.Equal(ComponentCatalog.Components.Count, components.GetArrayLength());

        // A known component with camelCased parameter metadata is present.
        var button = components.EnumerateArray().First(c => c.GetProperty("name").GetString() == "Button");
        Assert.NotEmpty(button.GetProperty("parameters").EnumerateArray());
        Assert.Equal("Variant", button.GetProperty("parameters")[0].GetProperty("name").GetString());
    }

    [Fact]
    public void ToJson_OmitsNullFields()
    {
        // Badge's ChildContent parameter has no Default/Required-null omission check.
        var json = ComponentCatalog.ToJson();
        Assert.DoesNotContain("\"default\": null", json, StringComparison.Ordinal);
    }
}
