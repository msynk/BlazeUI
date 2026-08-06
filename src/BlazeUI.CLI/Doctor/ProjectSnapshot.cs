namespace BlazeUI.Cli.Doctor;

/// <summary>
/// A filesystem-independent view of a project, so <see cref="DoctorAnalyzer"/>
/// can be tested without touching disk.
/// </summary>
public sealed record ProjectSnapshot
{
    /// <summary>Whether a <c>global.json</c> exists.</summary>
    public bool HasGlobalJson { get; init; }

    /// <summary>The SDK version pinned by <c>global.json</c>, if any.</summary>
    public string? SdkVersion { get; init; }

    /// <summary>The contents of each <c>.csproj</c> in the project directory.</summary>
    public IReadOnlyList<string> ProjectFiles { get; init; } = [];

    /// <summary>The contents of <c>Program.cs</c>, if present.</summary>
    public string? ProgramContents { get; init; }

    /// <summary>Whether BlazeUI design tokens are available (bundled file or Themes package).</summary>
    public bool HasThemeTokens { get; init; }

    /// <summary>The number of vendored BlazeUI component files under <c>Components/BlazeUI</c>.</summary>
    public int VendoredComponentCount { get; init; }

    /// <summary>Whether the vendored folder contains a <c>_Imports.razor</c> (needed to compile).</summary>
    public bool VendoredHasImports { get; init; }

    /// <summary>Whether any project file references a <c>BlazeUI.*</c> package or project.</summary>
    public bool ReferencesBlazeUIPackages { get; init; }

    /// <summary>Whether a project file references <c>BlazeUI.Core</c> (package or project reference).</summary>
    public bool ReferencesBlazeUICore { get; init; }
}
