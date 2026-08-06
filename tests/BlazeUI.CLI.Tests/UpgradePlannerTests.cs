using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class UpgradePlannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-upgrade-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;
    private readonly string _project;

    public UpgradePlannerTests()
    {
        _source = Path.Combine(_root, "source");
        _project = Path.Combine(_root, "project");
        Directory.CreateDirectory(_source);
        Directory.CreateDirectory(_project);
    }

    private void WriteSource(string rel, string content)
    {
        var full = Path.Combine(_source, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    private void WriteProject(string rel, string content)
    {
        var full = Path.Combine(_project, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    private static ComponentRegistry Registry() => new()
    {
        Version = "test",
        Items =
        [
            new RegistryItem
            {
                Name = "button",
                Files =
                [
                    new RegistryFile { Source = "Button.razor", Target = "Components/BlazeUI/Button.razor" },
                    new RegistryFile { Source = "Button.css", Target = "Components/BlazeUI/Button.css" },
                ],
            },
            new RegistryItem
            {
                Name = "badge",
                Files = [new RegistryFile { Source = "Badge.razor", Target = "Components/BlazeUI/Badge.razor" }],
            },
        ],
    };

    private FileSystemRegistrySource Source() => new(Registry(), _source);

    [Fact]
    public void Plan_ClassifiesUpToDate_Outdated_AndMissing()
    {
        WriteSource("Button.razor", "v2");
        WriteSource("Button.css", "same");
        WriteSource("Badge.razor", "b");

        // button is installed: one file matches, one differs, plus we delete a file to force Missing.
        WriteProject("Components/BlazeUI/Button.razor", "v1"); // outdated (source is v2)
        WriteProject("Components/BlazeUI/Button.css", "same"); // up-to-date
        // badge is NOT installed (no file) -> excluded entirely.

        var plan = UpgradePlanner.Plan(Source(), _project);

        // Only the button item is installed (2 files); badge excluded.
        Assert.Equal(2, plan.Count);
        Assert.Equal(UpgradeStatus.Outdated, plan.Single(e => e.Target.EndsWith("Button.razor")).Status);
        Assert.Equal(UpgradeStatus.UpToDate, plan.Single(e => e.Target.EndsWith("Button.css")).Status);
    }

    [Fact]
    public void Plan_MissingFile_ForInstalledItem()
    {
        WriteSource("Button.razor", "x");
        WriteSource("Button.css", "y");
        WriteProject("Components/BlazeUI/Button.razor", "x"); // installed via this file
        // Button.css intentionally absent -> Missing

        var plan = UpgradePlanner.Plan(Source(), _project);

        Assert.Equal(UpgradeStatus.Missing, plan.Single(e => e.Target.EndsWith("Button.css")).Status);
    }

    [Fact]
    public void Plan_NothingInstalled_ReturnsEmpty()
        => Assert.Empty(UpgradePlanner.Plan(Source(), _project));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
