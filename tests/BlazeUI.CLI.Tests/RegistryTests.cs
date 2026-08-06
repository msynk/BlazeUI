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

    [Fact]
    public void RepoRegistry_Version_ParsesAsSemVer()
    {
        var root = FindRepoRoot();
        var registry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));

        // registry.json is a hand-maintained data file; its version must stay a
        // valid SemVer 2.0 string (MAJOR.MINOR.PATCH with optional pre-release/build).
        Assert.Matches(
            @"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?(\+[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$",
            registry.Version);
    }

    [Fact]
    public void RepoRegistry_EverySourceFile_ExistsOnDisk()
    {
        var root = FindRepoRoot();
        var registry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));

        Assert.All(registry.Items, item =>
            Assert.All(item.Files, file =>
                Assert.True(
                    File.Exists(Path.Combine(root, file.Source)),
                    $"registry item '{item.Name}' references missing file '{file.Source}'")));
    }

    [Theory]
    [InlineData("input")]
    [InlineData("select")]
    [InlineData("checkbox")]
    [InlineData("formfield")]
    [InlineData("textarea")]
    [InlineData("radiogroup")]
    [InlineData("switch")]
    public void RepoRegistry_FormFieldConsumers_ShipFormFieldContext(string itemName)
    {
        var root = FindRepoRoot();
        var registry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));

        // These components reference FormFieldContext, so a standalone install
        // must copy it alongside them or the generated project will not compile.
        var item = Assert.Single(registry.Items, i => i.Name == itemName);
        Assert.Contains(item.Files, f =>
            f.Source == "src/BlazeUI.Components/Input/FormFieldContext.cs"
            && f.Target == "Components/BlazeUI/FormFieldContext.cs");
    }

    [Fact]
    public void RepoRegistry_DataGrid_DependsOnInputAndButton_AndResolvesTransitively()
    {
        var root = FindRepoRoot();
        var registry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));

        // DataGrid.razor references both <Button> and <Input>, so a standalone
        // install must pull both (and their transitive deps) in.
        var datagrid = Assert.Single(registry.Items, i => i.Name == "datagrid");
        Assert.Contains("input", datagrid.RegistryDependencies);
        Assert.Contains("button", datagrid.RegistryDependencies);

        var resolved = DependencyResolver.Resolve(registry, "datagrid").Select(i => i.Name).ToList();
        Assert.Contains("input", resolved);
        Assert.Contains("button", resolved);
        Assert.Contains("spinner", resolved); // transitive via button
        // A dependency is always installed before the item that needs it.
        Assert.True(resolved.IndexOf("input") < resolved.IndexOf("datagrid"));
        Assert.True(resolved.IndexOf("button") < resolved.IndexOf("datagrid"));
    }

    private static string FindRepoRoot()
    {
        var dir = AppContext.BaseDirectory;
        while (dir is not null && !File.Exists(Path.Combine(dir, "registry", "registry.json")))
        {
            dir = Path.GetDirectoryName(dir);
        }

        Assert.NotNull(dir);
        return dir;
    }
}
