using System.Text.Json;

namespace BlazeUI.Cli.Registry;

/// <summary>
/// Locates and parses the BlazeUI component registry.
/// </summary>
public static class RegistryLoader
{
    /// <summary>The registry file path, relative to a repository root.</summary>
    public const string RelativePath = "registry/registry.json";

    /// <summary>Parses registry JSON. Reflection-free via the source-gen context.</summary>
    /// <exception cref="FormatException">The JSON is empty or malformed.</exception>
    public static ComponentRegistry Parse(string json)
    {
        ComponentRegistry? registry;
        try
        {
            registry = JsonSerializer.Deserialize(json, RegistryJsonContext.Default.ComponentRegistry);
        }
        catch (JsonException ex)
        {
            throw new FormatException("The registry file is not valid JSON.", ex);
        }

        return registry ?? throw new FormatException("The registry file was empty.");
    }

    /// <summary>Loads and parses the registry at <paramref name="path"/>.</summary>
    public static ComponentRegistry Load(string path) => Parse(File.ReadAllText(path));

    /// <summary>
    /// Searches <paramref name="startDirectory"/> and its ancestors for
    /// <see cref="RelativePath"/>. Returns the full path, or <see langword="null"/>.
    /// </summary>
    public static string? Find(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "registry", "registry.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    /// <summary>The directory that source paths in the registry are relative to.</summary>
    public static string SourceRootFor(string registryFilePath)
        => Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(registryFilePath)))!;
}
