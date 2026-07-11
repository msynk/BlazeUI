using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class RegistryTests
{
    private const string Json =
        """
        {
          "version": "1.0.0",
          "items": [
            { "name": "spinner", "title": "Spinner", "description": "d", "type": "component",
              "registryDependencies": [], "files": [ { "source": "s/Spinner.razor", "target": "t/Spinner.razor" } ] },
            { "name": "button", "title": "Button", "description": "d", "type": "component",
              "registryDependencies": [ "spinner" ], "files": [ { "source": "s/Button.razor", "target": "t/Button.razor" } ] }
          ]
        }
        """;

    [Fact]
    public void Parse_ReadsItemsAndDependencies()
    {
        var registry = RegistryLoader.Parse(Json);

        Assert.Equal("1.0.0", registry.Version);
        Assert.Equal(2, registry.Items.Count);
        var button = Assert.Single(registry.Items, i => i.Name == "button");
        Assert.Equal("spinner", Assert.Single(button.RegistryDependencies));
        Assert.Equal("s/Button.razor", Assert.Single(button.Files).Source);
    }

    [Fact]
    public void Parse_Empty_Throws()
        => Assert.Throws<FormatException>(() => RegistryLoader.Parse("null"));

    [Fact]
    public void Parse_Malformed_Throws()
        => Assert.Throws<FormatException>(() => RegistryLoader.Parse("{ not json"));
}
