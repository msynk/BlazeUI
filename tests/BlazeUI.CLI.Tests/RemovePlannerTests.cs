using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class RemovePlannerTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-remove-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;
    private readonly string _project;

    public RemovePlannerTests()
    {
        _source = Path.Combine(_root, "source");
        _project = Path.Combine(_root, "project");
        Directory.CreateDirectory(_source);
        Directory.CreateDirectory(_project);
        WriteSource("Button.razor", "<button />");
        WriteSource("Size.cs", "public enum Size { }");
        WriteSource("Input.razor", "<input />");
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

    // button and input share Size.cs - the interesting removal scenario.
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
                Name = "input",
                Files =
                [
                    new RegistryFile { Source = "Input.razor", Target = "Components/BlazeUI/Input.razor" },
                    new RegistryFile { Source = "Size.cs", Target = "Components/BlazeUI/Size.cs" },
                ],
            },
        ],
    };

    private FileSystemRegistrySource Source() => new(Registry(), _source);

    private void InstallAll()
        => ComponentInstaller.Install(Registry().Items, Source(), _project);

    private string ProjectPath(string target) => Path.Combine(_project, target);

    [Fact]
    public void Plan_UnknownItem_Throws()
        => Assert.Throws<KeyNotFoundException>(() => RemovePlanner.Plan(Source(), _project, "nope"));

    [Fact]
    public void Remove_DeletesMatchingFiles_ButKeepsFilesSharedWithInstalledItems()
    {
        InstallAll();

        var plan = RemovePlanner.Plan(Source(), _project, "button");
        RemovePlanner.Apply(plan, _project);

        Assert.Equal(RemoveAction.Remove,
            plan.Single(e => e.Target == "Components/BlazeUI/Button.razor").Action);
        var shared = plan.Single(e => e.Target == "Components/BlazeUI/Size.cs");
        Assert.Equal(RemoveAction.KeepShared, shared.Action);
        Assert.Contains("input", shared.Reason, StringComparison.Ordinal);

        Assert.False(File.Exists(ProjectPath("Components/BlazeUI/Button.razor")));
        Assert.True(File.Exists(ProjectPath("Components/BlazeUI/Size.cs")));
        Assert.True(File.Exists(ProjectPath("Components/BlazeUI/Input.razor")));
    }

    [Fact]
    public void Remove_DeletesASharedFile_WhenTheOtherItemIsNotInstalled()
    {
        // Only button is installed; input never was, so Size.cs is fair game.
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var plan = RemovePlanner.Plan(Source(), _project, "button");
        RemovePlanner.Apply(plan, _project);

        Assert.All(plan, e => Assert.Equal(RemoveAction.Remove, e.Action));
        Assert.False(File.Exists(ProjectPath("Components/BlazeUI/Size.cs")));
    }

    [Fact]
    public void Remove_KeepsLocallyModifiedFiles_WithoutForce()
    {
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);
        File.WriteAllText(ProjectPath("Components/BlazeUI/Button.razor"), "<button>my edits</button>");

        var plan = RemovePlanner.Plan(Source(), _project, "button");
        RemovePlanner.Apply(plan, _project);

        var modified = plan.Single(e => e.Target == "Components/BlazeUI/Button.razor");
        Assert.Equal(RemoveAction.KeepModified, modified.Action);
        Assert.Contains("--force", modified.Reason, StringComparison.Ordinal);
        Assert.True(File.Exists(ProjectPath("Components/BlazeUI/Button.razor")));

        // The pristine shared file still goes (input is not installed).
        Assert.False(File.Exists(ProjectPath("Components/BlazeUI/Size.cs")));
    }

    [Fact]
    public void Remove_PristinePerManifestBaseline_IsRemovable_EvenWhenRegistryMovedOn()
    {
        // Install records the baseline hash; then upstream moves on while the local
        // copy stays untouched. It no longer matches the registry, but it does match
        // its manifest baseline, so it is removable without --force (finding #18).
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);
        WriteSource("Button.razor", "<button>v2 upstream</button>");

        var plan = RemovePlanner.Plan(Source(), _project, "button");
        RemovePlanner.Apply(plan, _project);

        var button = plan.Single(e => e.Target == "Components/BlazeUI/Button.razor");
        Assert.Equal(RemoveAction.Remove, button.Action);
        Assert.False(File.Exists(ProjectPath("Components/BlazeUI/Button.razor")));
    }

    [Fact]
    public void Remove_WithForce_DeletesModifiedFiles()
    {
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);
        File.WriteAllText(ProjectPath("Components/BlazeUI/Button.razor"), "<button>my edits</button>");

        var plan = RemovePlanner.Plan(Source(), _project, "button", force: true);
        RemovePlanner.Apply(plan, _project);

        Assert.Equal(RemoveAction.Remove,
            plan.Single(e => e.Target == "Components/BlazeUI/Button.razor").Action);
        Assert.False(File.Exists(ProjectPath("Components/BlazeUI/Button.razor")));
    }

    [Fact]
    public void Remove_AbsentFiles_AreReportedNotDeleted()
    {
        // Nothing installed at all.
        var plan = RemovePlanner.Plan(Source(), _project, "button");

        Assert.All(plan, e => Assert.Equal(RemoveAction.AlreadyAbsent, e.Action));
    }

    [Fact]
    public void Remove_UpdatesTheInstallManifest()
    {
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        RemovePlanner.Apply(RemovePlanner.Plan(Source(), _project, "button"), _project);

        var manifest = ManifestStore.Load(_project);
        Assert.DoesNotContain("Components/BlazeUI/Button.razor", manifest.Keys);
        Assert.DoesNotContain("Components/BlazeUI/Size.cs", manifest.Keys);
    }
}
