namespace BlazeUI.Cli;

/// <summary>
/// The canonical list of BlazeUI packages, surfaced by <c>blaze list</c>. Kept
/// here (rather than reflected) so the CLI has no runtime dependency on the
/// libraries it describes.
/// </summary>
internal static class EcosystemCatalog
{
    public static readonly IReadOnlyList<(string Id, string Description)> Packages =
    [
        ("BlazeUI.Core", "Foundation primitives"),
        ("BlazeUI.Themes", "Theme engine"),
        ("BlazeUI.Icons", "Icon infrastructure"),
        ("BlazeUI.Motion", "Animation framework"),
        ("BlazeUI.Components", "Production-ready UI components"),
        ("BlazeUI.Forms", "Advanced form system"),
        ("BlazeUI.DataGrid", "Enterprise data grid"),
        ("BlazeUI.Charts", "Native Blazor charts"),
        ("BlazeUI.Blocks", "Copy-paste application sections"),
        ("BlazeUI.DevTools", "Development diagnostics"),
        ("BlazeUI.CodeGen", "AI-assisted code generation"),
        ("BlazeUI.CLI", "Developer tooling"),
    ];
}
