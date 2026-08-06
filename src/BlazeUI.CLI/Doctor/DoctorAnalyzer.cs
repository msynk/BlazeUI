namespace BlazeUI.Cli.Doctor;

/// <summary>
/// Turns a <see cref="ProjectSnapshot"/> into a list of diagnostics. Pure and
/// deterministic - no filesystem access - so it is trivially testable.
/// </summary>
public static class DoctorAnalyzer
{
    private static readonly string[] BlazorMarkers =
    [
        "Microsoft.NET.Sdk.Web",
        "Microsoft.NET.Sdk.Razor",
        "Microsoft.AspNetCore.Components",
    ];

    /// <summary>Analyzes a project snapshot and returns findings, most-fundamental first.</summary>
    public static IReadOnlyList<Diagnostic> Analyze(ProjectSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var diagnostics = new List<Diagnostic>
        {
            snapshot.HasGlobalJson
                ? new Diagnostic(DiagnosticLevel.Ok, "SDK pinned",
                    snapshot.SdkVersion is null ? null : $"global.json → {snapshot.SdkVersion}")
                : new Diagnostic(DiagnosticLevel.Warning, "SDK not pinned",
                    "Add a global.json to pin the .NET SDK version for reproducible builds."),
        };

        var isBlazor = snapshot.ProjectFiles.Any(
            content => BlazorMarkers.Any(marker => content.Contains(marker, StringComparison.Ordinal)));

        diagnostics.Add(isBlazor
            ? new Diagnostic(DiagnosticLevel.Ok, "Blazor project detected")
            : new Diagnostic(DiagnosticLevel.Error, "No Blazor project found",
                "Run 'blaze doctor' from a Blazor application directory (or pass --path)."));

        var wired = (snapshot.ProgramContents?.Contains("AddBlazeUI", StringComparison.Ordinal) ?? false)
            || snapshot.VendoredComponentCount > 0
            || snapshot.ReferencesBlazeUIPackages;

        diagnostics.Add(wired
            ? new Diagnostic(DiagnosticLevel.Ok, "BlazeUI is set up")
            : new Diagnostic(DiagnosticLevel.Warning, "BlazeUI not detected",
                "Run 'blaze add <component>' or add AddBlazeUI() in Program.cs."));

        diagnostics.Add(snapshot.HasThemeTokens
            ? new Diagnostic(DiagnosticLevel.Ok, "Theme tokens present")
            : new Diagnostic(DiagnosticLevel.Warning, "Theme tokens missing",
                "Run 'blaze add theme' so components pick up the design tokens."));

        if (snapshot.VendoredComponentCount > 0)
        {
            diagnostics.Add(new Diagnostic(DiagnosticLevel.Ok,
                $"{snapshot.VendoredComponentCount} vendored component file(s)",
                "Under Components/BlazeUI - this is your code, edit freely."));

            diagnostics.Add(snapshot.VendoredHasImports
                ? new Diagnostic(DiagnosticLevel.Ok, "Vendored _Imports.razor present")
                : new Diagnostic(DiagnosticLevel.Warning, "Vendored _Imports.razor missing",
                    "Vendored components need Components/BlazeUI/_Imports.razor for their @using directives - re-run 'blaze add <component>' to create it."));

            diagnostics.Add(snapshot.ReferencesBlazeUICore
                ? new Diagnostic(DiagnosticLevel.Ok, "BlazeUI.Core is referenced")
                : new Diagnostic(DiagnosticLevel.Warning, "BlazeUI.Core reference missing",
                    "Vendored components build on BlazeUI.Core primitives - run 'dotnet add package BlazeUI.Core'."));
        }

        return diagnostics;
    }

    /// <summary>The number of <see cref="DiagnosticLevel.Error"/> diagnostics.</summary>
    public static int CountErrors(IEnumerable<Diagnostic> diagnostics)
        => diagnostics.Count(d => d.Level == DiagnosticLevel.Error);
}
