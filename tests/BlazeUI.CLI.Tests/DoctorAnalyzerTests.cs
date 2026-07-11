using BlazeUI.Cli.Doctor;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class DoctorAnalyzerTests
{
    private static Diagnostic Find(IReadOnlyList<Diagnostic> diagnostics, string titleContains)
        => diagnostics.First(d => d.Title.Contains(titleContains, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void NoProject_ReportsBlazorError()
    {
        var diagnostics = DoctorAnalyzer.Analyze(new ProjectSnapshot());

        Assert.Equal(DiagnosticLevel.Error, Find(diagnostics, "Blazor").Level);
        Assert.Equal(1, DoctorAnalyzer.CountErrors(diagnostics));
    }

    [Fact]
    public void HealthyProject_HasNoErrors()
    {
        var snapshot = new ProjectSnapshot
        {
            HasGlobalJson = true,
            SdkVersion = "10.0.301",
            ProjectFiles = ["<Project Sdk=\"Microsoft.NET.Sdk.Web\">...</Project>"],
            ProgramContents = "builder.Services.AddBlazeUI();",
            HasThemeTokens = true,
            VendoredComponentCount = 6,
            ReferencesBlazeUIPackages = false,
        };

        var diagnostics = DoctorAnalyzer.Analyze(snapshot);

        Assert.Equal(0, DoctorAnalyzer.CountErrors(diagnostics));
        Assert.Equal(DiagnosticLevel.Ok, Find(diagnostics, "Blazor").Level);
        Assert.Equal(DiagnosticLevel.Ok, Find(diagnostics, "BlazeUI is set up").Level);
        Assert.Equal(DiagnosticLevel.Ok, Find(diagnostics, "Theme tokens").Level);
        Assert.Contains(diagnostics, d => d.Title.Contains("vendored", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BlazorProject_WithoutBlazeUI_WarnsButDoesNotError()
    {
        var snapshot = new ProjectSnapshot
        {
            ProjectFiles = ["<Project Sdk=\"Microsoft.NET.Sdk.Web\"></Project>"],
            ProgramContents = "var builder = WebApplication.CreateBuilder(args);",
        };

        var diagnostics = DoctorAnalyzer.Analyze(snapshot);

        Assert.Equal(0, DoctorAnalyzer.CountErrors(diagnostics));
        Assert.Equal(DiagnosticLevel.Warning, Find(diagnostics, "BlazeUI not detected").Level);
        Assert.Equal(DiagnosticLevel.Warning, Find(diagnostics, "Theme tokens missing").Level);
        Assert.Equal(DiagnosticLevel.Warning, Find(diagnostics, "SDK not pinned").Level);
    }

    [Fact]
    public void PackageReference_CountsAsWired_AndProvidesTokens()
    {
        // The inspector sets HasThemeTokens when a BlazeUI package is referenced
        // (the Themes package ships the tokens); the analyzer just consumes the snapshot.
        var snapshot = new ProjectSnapshot
        {
            ProjectFiles = ["<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PackageReference Include=\"BlazeUI.Components\" /></Project>"],
            ReferencesBlazeUIPackages = true,
            HasThemeTokens = true,
        };

        var diagnostics = DoctorAnalyzer.Analyze(snapshot);

        Assert.Equal(DiagnosticLevel.Ok, Find(diagnostics, "BlazeUI is set up").Level);
        Assert.Equal(DiagnosticLevel.Ok, Find(diagnostics, "Theme tokens").Level);
    }
}
