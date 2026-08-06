namespace BlazeUI.Cli.Registry;

/// <summary>
/// A registry backed by a <c>registry.json</c> on disk; source paths resolve
/// relative to the repository root the registry lives in.
/// </summary>
public sealed class FileSystemRegistrySource : IRegistrySource
{
    private readonly string _sourceRoot;

    /// <summary>Loads the registry at <paramref name="registryFilePath"/>.</summary>
    /// <exception cref="FormatException">The registry JSON is malformed.</exception>
    /// <exception cref="IOException">The registry file cannot be read.</exception>
    public FileSystemRegistrySource(string registryFilePath)
        : this(
            RegistryLoader.Load(registryFilePath),
            RegistryLoader.SourceRootFor(registryFilePath),
            Path.GetFullPath(registryFilePath))
    {
    }

    /// <summary>
    /// Wraps an already-parsed <paramref name="registry"/> whose source paths
    /// are relative to <paramref name="sourceRoot"/>.
    /// </summary>
    public FileSystemRegistrySource(ComponentRegistry registry, string sourceRoot, string? origin = null)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);

        Registry = registry;
        _sourceRoot = sourceRoot;
        Origin = origin ?? sourceRoot;
    }

    public ComponentRegistry Registry { get; }

    public string Origin { get; }

    public string? ReadFile(string sourcePath)
    {
        var fullPath = Path.GetFullPath(Path.Combine(_sourceRoot, sourcePath));
        return File.Exists(fullPath) ? File.ReadAllText(fullPath) : null;
    }
}
