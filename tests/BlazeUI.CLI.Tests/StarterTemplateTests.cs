using BlazeUI.Cli.Scaffolding;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class StarterTemplateTests
{
    [Fact]
    public void Build_ProducesTheCoreProjectFiles()
    {
        var files = StarterTemplate.Build("Acme");

        Assert.Contains("Acme.csproj", files.Keys);
        Assert.Contains("Program.cs", files.Keys);
        Assert.Contains("Components/App.razor", files.Keys);
        Assert.Contains("Components/Pages/Home.razor", files.Keys);
        Assert.Contains("wwwroot/app.css", files.Keys);
    }

    [Fact]
    public void Build_SubstitutesProjectNameInPathsAndContent()
    {
        var files = StarterTemplate.Build("Acme");

        Assert.Contains("<RootNamespace>Acme</RootNamespace>", files["Acme.csproj"]);
        Assert.Contains("using Acme.Components;", files["Program.cs"]);
        Assert.DoesNotContain(StarterTemplate.Token, files["Acme.csproj"]);
        Assert.DoesNotContain(StarterTemplate.Token, files["Components/App.razor"]);
    }

    [Fact]
    public void Build_AppReferencesTheStyleBundleForTheProject()
    {
        var files = StarterTemplate.Build("Acme");

        Assert.Contains("Acme.styles.css", files["Components/App.razor"]);
    }
}
