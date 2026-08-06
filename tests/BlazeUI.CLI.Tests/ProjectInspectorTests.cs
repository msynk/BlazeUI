using BlazeUI.Cli.Doctor;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class ProjectInspectorTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "blaze-doctor-" + Guid.NewGuid().ToString("N"));

    private void Write(string relativePath, string content)
    {
        var full = Path.Combine(_dir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    [Fact]
    public void Inspect_ReadsAllSignals_FromDisk()
    {
        Write("global.json", """{ "sdk": { "version": "10.0.301" } }""");
        Write("MyApp.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><ItemGroup><ProjectReference Include=\"..\\BlazeUI.Components\\BlazeUI.Components.csproj\" /></ItemGroup></Project>");
        Write("Program.cs", "builder.Services.AddBlazeUI();");
        Write("wwwroot/blazeui-tokens.css", ":root{}");
        Write("Components/BlazeUI/Button.razor", "<button></button>");
        Write("Components/BlazeUI/ButtonClasses.cs", "// class");

        var snapshot = ProjectInspector.Inspect(_dir);

        Assert.True(snapshot.HasGlobalJson);
        Assert.Equal("10.0.301", snapshot.SdkVersion);
        Assert.Single(snapshot.ProjectFiles);
        Assert.Contains("AddBlazeUI", snapshot.ProgramContents!, StringComparison.Ordinal);
        Assert.True(snapshot.HasThemeTokens);
        Assert.True(snapshot.ReferencesBlazeUIPackages);
        Assert.Equal(2, snapshot.VendoredComponentCount);

        // And it analyzes clean.
        Assert.Equal(0, DoctorAnalyzer.CountErrors(DoctorAnalyzer.Analyze(snapshot)));
    }

    [Fact]
    public void Inspect_DetectsTheVendoredImportsFile()
    {
        Write("Components/BlazeUI/Button.razor", "<button></button>");

        Assert.False(ProjectInspector.Inspect(_dir).VendoredHasImports);

        Write("Components/BlazeUI/_Imports.razor", "@using BlazeUI.Core");

        Assert.True(ProjectInspector.Inspect(_dir).VendoredHasImports);
    }

    [Fact]
    public void Inspect_DetectsABlazeUICorePackageReference()
    {
        Write("MyApp.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><ItemGroup><PackageReference Include=\"BlazeUI.Core\" /></ItemGroup></Project>");

        Assert.True(ProjectInspector.Inspect(_dir).ReferencesBlazeUICore);
    }

    [Fact]
    public void Inspect_DetectsABlazeUICoreProjectReference()
    {
        Write("MyApp.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><ItemGroup><ProjectReference Include=\"..\\BlazeUI.Core\\BlazeUI.Core.csproj\" /></ItemGroup></Project>");

        Assert.True(ProjectInspector.Inspect(_dir).ReferencesBlazeUICore);
    }

    [Fact]
    public void Inspect_OtherBlazeUIPackages_DoNotCountAsACoreReference()
    {
        Write("MyApp.csproj",
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><ItemGroup><PackageReference Include=\"BlazeUI.Components\" /></ItemGroup></Project>");

        var snapshot = ProjectInspector.Inspect(_dir);

        Assert.True(snapshot.ReferencesBlazeUIPackages);
        Assert.False(snapshot.ReferencesBlazeUICore);
    }

    [Fact]
    public void Inspect_MissingDirectory_ReturnsEmptySnapshot()
    {
        var snapshot = ProjectInspector.Inspect(Path.Combine(_dir, "does-not-exist"));

        Assert.False(snapshot.HasGlobalJson);
        Assert.Empty(snapshot.ProjectFiles);
        Assert.Equal(0, snapshot.VendoredComponentCount);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }
}
