using System.Reflection;

namespace BlazeUI.Cli.Registry;

/// <summary>
/// The registry baked into the <c>blaze</c> tool at build time (the repo's
/// <c>registry/registry.json</c> plus every component source tree it can
/// reference). This is the fallback that makes a globally installed tool work
/// outside the BlazeUI repository.
/// </summary>
public sealed class EmbeddedRegistrySource : IRegistrySource
{
    private const string Prefix = "vendor/";
    private const string RegistryResource = "registry.json";

    private static readonly Lazy<EmbeddedRegistrySource> Cached = new(() => new EmbeddedRegistrySource());

    /// <summary>The process-wide instance (resources are immutable).</summary>
    public static EmbeddedRegistrySource Instance => Cached.Value;

    // Normalized ("/"-separated) resource path -> actual manifest resource name.
    // MSBuild's %(RecursiveDir) uses the host separator, so names may contain "\".
    private readonly Dictionary<string, string> _resources;
    private readonly Assembly _assembly = typeof(EmbeddedRegistrySource).Assembly;

    private EmbeddedRegistrySource()
    {
        _resources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in _assembly.GetManifestResourceNames())
        {
            var normalized = name.Replace('\\', '/');
            if (normalized.StartsWith(Prefix, StringComparison.Ordinal))
            {
                _resources[normalized[Prefix.Length..]] = name;
            }
        }

        var json = ReadResource(RegistryResource)
            ?? throw new InvalidOperationException("The embedded registry resource is missing from this build of blaze.");
        Registry = RegistryLoader.Parse(json);
    }

    public ComponentRegistry Registry { get; }

    public string Origin => "embedded registry (bundled with the blaze tool)";

    public string? ReadFile(string sourcePath) => ReadResource(sourcePath.Replace('\\', '/'));

    private string? ReadResource(string normalizedPath)
    {
        if (!_resources.TryGetValue(normalizedPath, out var resourceName))
        {
            return null;
        }

        using var stream = _assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
