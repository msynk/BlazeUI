using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

[Collection(CliSerialGroup.Name)]
public sealed class RegistrySourceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-source-" + Guid.NewGuid().ToString("N"));
    private readonly string? _savedRegistryEnv;

    public RegistrySourceTests()
    {
        // These tests set/clear BLAZE_REGISTRY; snapshot and restore it so a leak
        // never affects other CLI tests (finding #20).
        _savedRegistryEnv = Environment.GetEnvironmentVariable("BLAZE_REGISTRY");
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", null);
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("BLAZE_REGISTRY", _savedRegistryEnv);
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temp directory.
        }
    }

    [Fact]
    public void Resolve_OutsideARepo_FallsBackToTheEmbeddedRegistry()
    {
        // A temp directory has no registry/registry.json anywhere above it, so a
        // globally installed tool must land on the embedded copy.
        var source = RegistryResolver.Resolve(null, _root);

        Assert.IsType<EmbeddedRegistrySource>(source);
        Assert.NotEmpty(source.Registry.Items);
        Assert.Contains(source.Registry.Items, i => i.Name == "button");
    }

    [Fact]
    public void EmbeddedRegistry_CoversEveryRegistrySourcePath()
    {
        // Drift guard: every source path in registry/registry.json must be
        // readable from (and identical to) the resources embedded in the CLI.
        var root = FindRepoRoot();
        var registry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));
        var embedded = EmbeddedRegistrySource.Instance;

        Assert.All(registry.Items, item =>
            Assert.All(item.Files, file =>
            {
                var content = embedded.ReadFile(file.Source);
                Assert.True(content is not null,
                    $"registry item '{item.Name}' source '{file.Source}' is not embedded in the CLI");
                Assert.Equal(File.ReadAllText(Path.Combine(root, file.Source)), content);
            }));
    }

    [Fact]
    public void EmbeddedRegistry_MatchesTheRepoRegistryIndex()
    {
        var root = FindRepoRoot();
        var repoRegistry = RegistryLoader.Parse(File.ReadAllText(Path.Combine(root, "registry", "registry.json")));

        var embedded = EmbeddedRegistrySource.Instance.Registry;

        Assert.Equal(repoRegistry.Version, embedded.Version);
        Assert.Equal(repoRegistry.Items.Select(i => i.Name), embedded.Items.Select(i => i.Name));
    }

    [Fact]
    public void Resolve_ExplicitPath_WinsOverDiscoveryAndFallback()
    {
        var path = WriteRegistry("explicit.json");

        var source = RegistryResolver.Resolve(path, _root);

        var fs = Assert.IsType<FileSystemRegistrySource>(source);
        Assert.Contains(fs.Registry.Items, i => i.Name == "zephyr-widget");
    }

    [Fact]
    public void Resolve_ExplicitMissingPath_Throws()
        => Assert.Throws<FileNotFoundException>(
            () => RegistryResolver.Resolve(Path.Combine(_root, "nope", "registry.json"), _root));

    [Fact]
    public void Resolve_EnvironmentVariable_OverridesTheFallback()
    {
        var path = WriteRegistry("env.json");
        Environment.SetEnvironmentVariable(RegistryResolver.EnvironmentVariable, path);
        try
        {
            var source = RegistryResolver.Resolve(null, _root);

            var fs = Assert.IsType<FileSystemRegistrySource>(source);
            Assert.Contains(fs.Registry.Items, i => i.Name == "zephyr-widget");
        }
        finally
        {
            Environment.SetEnvironmentVariable(RegistryResolver.EnvironmentVariable, null);
        }
    }

    [Fact]
    public void Resolve_WalkUpDiscovery_StillWinsOverTheEmbeddedFallback()
    {
        // Repo-local development keeps using the on-disk registry.
        var repoDir = Path.Combine(_root, "repo", "nested");
        Directory.CreateDirectory(Path.Combine(_root, "repo", "registry"));
        Directory.CreateDirectory(repoDir);
        File.Copy(WriteRegistry("walkup.json"), Path.Combine(_root, "repo", "registry", "registry.json"));

        var source = RegistryResolver.Resolve(null, repoDir);

        var fs = Assert.IsType<FileSystemRegistrySource>(source);
        Assert.Contains(fs.Registry.Items, i => i.Name == "zephyr-widget");
    }

    [Fact]
    public void EmbeddedRegistry_CanInstallIntoAProject()
    {
        // End to end: no registry on disk, still able to vendor a component.
        var project = Path.Combine(_root, "app");
        Directory.CreateDirectory(project);
        var embedded = EmbeddedRegistrySource.Instance;
        var plan = DependencyResolver.Resolve(embedded.Registry, "button");

        var outcomes = ComponentInstaller.Install(plan, embedded, project);

        Assert.DoesNotContain(outcomes, o => o.Status == InstallStatus.MissingSource);
        Assert.True(File.Exists(Path.Combine(project, "Components", "BlazeUI", "Button.razor")));
        Assert.True(File.Exists(Path.Combine(project, "Components", "BlazeUI", "Spinner.razor")));
        Assert.True(File.Exists(Path.Combine(project, "Components", "BlazeUI", "_Imports.razor")));
    }

    private string WriteRegistry(string fileName)
    {
        var path = Path.Combine(_root, fileName);
        File.WriteAllText(path,
            """
            {
              "version": "1.0.0",
              "items": [
                { "name": "zephyr-widget", "title": "Zephyr", "description": "A test-only component", "type": "component",
                  "registryDependencies": [], "files": [ { "source": "s/Zephyr.razor", "target": "t/Zephyr.razor" } ] }
              ]
            }
            """);
        return path;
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
