using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class ComponentInstallerTests : IDisposable
{
    private const string ButtonContent = "@namespace BlazeUI.Components\n<button>v1</button>";
    private const string SizeContent = "namespace BlazeUI.Components;\npublic enum Size { }";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "blaze-install-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;
    private readonly string _project;

    public ComponentInstallerTests()
    {
        _source = Path.Combine(_root, "source");
        _project = Path.Combine(_root, "project");
        Directory.CreateDirectory(_source);
        Directory.CreateDirectory(_project);
        WriteSource("Button.razor", ButtonContent);
        WriteSource("Size.cs", SizeContent);
        WriteSource("tokens.css", ":root { }");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private void WriteSource(string relativePath, string content)
    {
        var full = Path.Combine(_source, relativePath);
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
                    new RegistryFile { Source = "Size.cs", Target = "Components/BlazeUI/Size.cs" },
                ],
            },
            new RegistryItem
            {
                Name = "theme",
                Files = [new RegistryFile { Source = "tokens.css", Target = "wwwroot/blazeui-tokens.css" }],
            },
        ],
    };

    private FileSystemRegistrySource Source() => new(Registry(), _source);

    private string ImportsPath => Path.Combine(_project, "Components", "BlazeUI", "_Imports.razor");

    [Fact]
    public void Install_WritesAnImportsFile_WithTheRequiredUsings()
    {
        var outcomes = ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        Assert.Contains(outcomes, o =>
            o.Target == "Components/BlazeUI/_Imports.razor" && o.Status == InstallStatus.Copied);

        var imports = File.ReadAllText(ImportsPath);
        // @namespace keeps the generated imports class out of the app's
        // folder-derived namespace (which would shadow the BlazeUI root).
        Assert.Contains("@namespace BlazeUI.Components", imports, StringComparison.Ordinal);
        Assert.Contains("@using Microsoft.AspNetCore.Components.Web", imports, StringComparison.Ordinal);
        Assert.Contains("@using Microsoft.JSInterop", imports, StringComparison.Ordinal);
        // The vendored sources declare BlazeUI.Components, so it is importable.
        Assert.Contains("@using BlazeUI.Components", imports, StringComparison.Ordinal);
        // BlazeUI.Core is not referenced by the project and not vendored:
        // importing it would break the build with CS0234.
        Assert.DoesNotContain("BlazeUI.Core", imports, StringComparison.Ordinal);
        Assert.DoesNotContain("BlazeUI.Icons", imports, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_ProjectReferencingCore_GetsTheCoreUsings()
    {
        File.WriteAllText(Path.Combine(_project, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><ItemGroup><PackageReference Include=\"BlazeUI.Core\" /></ItemGroup></Project>");

        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var imports = File.ReadAllText(ImportsPath);
        Assert.Contains("@using BlazeUI.Core", imports, StringComparison.Ordinal);
        Assert.Contains("@using BlazeUI.Core.Theming", imports, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_StyleOnlyItem_DoesNotWriteAnImportsFile()
    {
        // 'theme' vendors no .razor files, so no folder needs the imports.
        var outcomes = ComponentInstaller.Install([Registry().Items[1]], Source(), _project);

        Assert.DoesNotContain(outcomes, o => o.Target.EndsWith("_Imports.razor", StringComparison.Ordinal));
        Assert.False(File.Exists(ImportsPath));
    }

    [Fact]
    public void Install_AppendsMissingUsings_WithoutClobberingAUserModifiedImportsFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ImportsPath)!);
        File.WriteAllText(ImportsPath, "@using My.Custom.Namespace\n");

        var outcomes = ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        Assert.Contains(outcomes, o =>
            o.Target == "Components/BlazeUI/_Imports.razor" && o.Status == InstallStatus.Updated);

        var imports = File.ReadAllText(ImportsPath);
        Assert.Contains("@using My.Custom.Namespace", imports, StringComparison.Ordinal); // user content kept
        Assert.Contains("@using BlazeUI.Components", imports, StringComparison.Ordinal); // needs appended
        // A merged file missing the @namespace directive gets it prepended, so the
        // folder-derived namespace never shadows BlazeUI.* (see finding #16).
        Assert.Contains("@namespace BlazeUI.Components", imports, StringComparison.Ordinal);
        Assert.StartsWith("@namespace BlazeUI.Components", imports, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_AppendsUsings_UsingTheFilesExistingEol()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ImportsPath)!);
        // A CRLF file already carrying the @namespace directive.
        File.WriteAllText(ImportsPath, "@namespace BlazeUI.Components\r\n@using My.Custom.Namespace\r\n");

        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var imports = File.ReadAllText(ImportsPath);
        Assert.Contains("@using BlazeUI.Components", imports, StringComparison.Ordinal);
        // No mixed line endings: after stripping CRLF pairs, no lone LF remains (#17).
        var withoutCrlf = imports.Replace("\r\n", string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', withoutCrlf);
    }

    [Fact]
    public void Install_MergeMissingNamespace_PrependsTheNamespaceDirective()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ImportsPath)!);
        // A user file WITHOUT @namespace: the merge must add it (finding #16).
        File.WriteAllText(ImportsPath, "@using My.Custom.Namespace\n");

        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var imports = File.ReadAllText(ImportsPath);
        Assert.StartsWith("@namespace BlazeUI.Components", imports, StringComparison.Ordinal);
        Assert.Contains("@using My.Custom.Namespace", imports, StringComparison.Ordinal);
    }

    [Fact]
    public void Install_WithForce_ReplacesAModifiedImportsFileWithTheCanonicalContent()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ImportsPath)!);
        File.WriteAllText(ImportsPath, "@using My.Custom.Namespace\n");

        var outcomes = ComponentInstaller.Install([Registry().Items[0]], Source(), _project, force: true);

        Assert.Contains(outcomes, o =>
            o.Target == "Components/BlazeUI/_Imports.razor" && o.Status == InstallStatus.Overwritten);
        Assert.Equal(ComponentInstaller.ComposeImports(["BlazeUI.Components"]), File.ReadAllText(ImportsPath));
    }

    [Fact]
    public void Install_Reinstall_LeavesACompleteImportsFileAlone()
    {
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var outcomes = ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        Assert.DoesNotContain(outcomes, o => o.Target.EndsWith("_Imports.razor", StringComparison.Ordinal));
    }

    [Fact]
    public void Install_DryRun_TouchesNothing()
    {
        var outcomes = ComponentInstaller.Install([Registry().Items[0]], Source(), _project, dryRun: true);

        Assert.Contains(outcomes, o => o.Status == InstallStatus.Copied);
        Assert.False(File.Exists(Path.Combine(_project, "Components", "BlazeUI", "Button.razor")));
        Assert.False(File.Exists(ImportsPath));
        Assert.False(File.Exists(Path.Combine(_project, ManifestStore.FileName)));
    }

    [Fact]
    public void Install_RecordsInstalledHashesInTheManifest()
    {
        ComponentInstaller.Install([Registry().Items[0]], Source(), _project);

        var manifest = ManifestStore.Load(_project);
        Assert.Equal(ManifestStore.Hash(ButtonContent), manifest["Components/BlazeUI/Button.razor"]);
        Assert.Equal(ManifestStore.Hash(SizeContent), manifest["Components/BlazeUI/Size.cs"]);
    }

    [Fact]
    public void Install_MissingSource_IsReported()
    {
        var registry = new RegistryItem
        {
            Name = "broken",
            Files = [new RegistryFile { Source = "Nope.razor", Target = "Components/BlazeUI/Nope.razor" }],
        };

        var outcomes = ComponentInstaller.Install([registry], Source(), _project);

        Assert.Contains(outcomes, o =>
            o.Target == "Components/BlazeUI/Nope.razor" && o.Status == InstallStatus.MissingSource);
    }
}
