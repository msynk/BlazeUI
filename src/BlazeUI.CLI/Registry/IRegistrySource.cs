namespace BlazeUI.Cli.Registry;

/// <summary>
/// A resolved registry: the parsed index plus access to the component source
/// files its items reference, wherever they live (local filesystem, resources
/// embedded in the tool, or an HTTP server).
/// </summary>
public interface IRegistrySource
{
    /// <summary>The parsed registry index.</summary>
    ComponentRegistry Registry { get; }

    /// <summary>A human-readable description of where the registry came from.</summary>
    string Origin { get; }

    /// <summary>
    /// Reads the content of the registry-relative <paramref name="sourcePath"/>,
    /// or <see langword="null"/> when the file cannot be found.
    /// </summary>
    string? ReadFile(string sourcePath);
}
