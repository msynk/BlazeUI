using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class DiffPlannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-diff-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;
    private readonly string _project;

    public DiffPlannerTests()
    {
        _source = Path.Combine(_root, "source");
        _project = Path.Combine(_root, "project");
        Directory.CreateDirectory(_source);
        Directory.CreateDirectory(_project);
        WriteSource("Button.razor", "line1\nline2\nline3");
        WriteSource("Size.cs", "public enum Size { }");
        WriteSource("Badge.razor", "<span />");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private void WriteSource(string relativePath, string content)
        => File.WriteAllText(Path.Combine(_source, relativePath), content);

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
                    new RegistryFile { Source = "Size.cs", Target = "Components/BlazeUI/Size.cs" },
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

    private void InstallButton()
        => ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

    private string ProjectPath(string target) => Path.Combine(_project, target);

    [Fact]
    public void Plan_UnknownItem_Throws()
        => Assert.Throws<KeyNotFoundException>(() => DiffPlanner.Plan(Source(), _project, "nope"));

    [Fact]
    public void Plan_NothingInstalled_ReturnsEmpty()
        => Assert.Empty(DiffPlanner.Plan(Source(), _project));

    [Fact]
    public void Plan_FreshInstall_IsUpToDate()
    {
        InstallButton();

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        Assert.All(entries, e => Assert.Equal(DiffStatus.UpToDate, e.Status));
        Assert.All(entries, e => Assert.Equal((0, 0), (e.AddedLines, e.RemovedLines)));
    }

    [Fact]
    public void Plan_LocalEdit_IsModified_WithLineCounts()
    {
        InstallButton();
        // Replace line2 with two new lines: registry would add back 1 line
        // (line2) and drop 2 local lines.
        File.WriteAllText(ProjectPath("Components/BlazeUI/Button.razor"), "line1\nmine-a\nmine-b\nline3");

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        var button = entries.Single(e => e.Target == "Components/BlazeUI/Button.razor");
        Assert.Equal(DiffStatus.Modified, button.Status);
        Assert.Equal(1, button.AddedLines);
        Assert.Equal(2, button.RemovedLines);
    }

    [Fact]
    public void Plan_LocalCopyDiffersOnlyByLineEndings_IsUpToDate()
    {
        InstallButton();
        // Rewrite the local copy with CRLF endings but identical content; EOL
        // normalization means the diff must read clean, not modified (#17).
        var crlf = "line1\r\nline2\r\nline3".ReplaceLineEndings("\r\n");
        File.WriteAllText(ProjectPath("Components/BlazeUI/Button.razor"), crlf);

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        var button = entries.Single(e => e.Target == "Components/BlazeUI/Button.razor");
        Assert.Equal(DiffStatus.UpToDate, button.Status);
        Assert.Equal((0, 0), (button.AddedLines, button.RemovedLines));
    }

    [Fact]
    public void Plan_UpstreamChange_IsOutdated()
    {
        InstallButton();
        // The local copy still matches its install hash; only the registry moved.
        WriteSource("Button.razor", "line1\nline2\nline3\nline4");

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        var button = entries.Single(e => e.Target == "Components/BlazeUI/Button.razor");
        Assert.Equal(DiffStatus.Outdated, button.Status);
        Assert.Equal(1, button.AddedLines);
        Assert.Equal(0, button.RemovedLines);
    }

    [Fact]
    public void Plan_WithoutAManifestBaseline_ADifferenceCountsAsOutdated()
    {
        // Vendored by hand (or an older CLI): no manifest entry to attribute the change.
        Directory.CreateDirectory(ProjectPath("Components/BlazeUI"));
        File.WriteAllText(ProjectPath("Components/BlazeUI/Button.razor"), "something else");
        File.WriteAllText(ProjectPath("Components/BlazeUI/Size.cs"), "public enum Size { }");

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        Assert.Equal(DiffStatus.Outdated,
            entries.Single(e => e.Target == "Components/BlazeUI/Button.razor").Status);
    }

    [Fact]
    public void Plan_DeletedFile_IsMissing()
    {
        InstallButton();
        File.Delete(ProjectPath("Components/BlazeUI/Size.cs"));

        var entries = DiffPlanner.Plan(Source(), _project, "button");

        var size = entries.Single(e => e.Target == "Components/BlazeUI/Size.cs");
        Assert.Equal(DiffStatus.Missing, size.Status);
        Assert.Equal(1, size.AddedLines); // the whole one-line file would come back
    }

    [Fact]
    public void Plan_WithoutAName_CoversOnlyInstalledItems()
    {
        InstallButton();
        // badge is not installed.

        var entries = DiffPlanner.Plan(Source(), _project);

        Assert.All(entries, e => Assert.Equal("button", e.Item));
    }
}
