namespace BlazeUI.Cli.Registry;

/// <summary>
/// Turns a registry reference into an <see cref="IRegistrySource"/>. Resolution
/// order: explicit <c>--registry</c> (path or http(s) URL), the
/// <c>BLAZE_REGISTRY</c> environment variable, walk-up discovery of
/// <c>registry/registry.json</c> from the current directory, and finally the
/// registry embedded in the tool itself.
/// </summary>
public static class RegistryResolver
{
    /// <summary>Environment variable that overrides the default registry.</summary>
    public const string EnvironmentVariable = "BLAZE_REGISTRY";

    /// <summary>
    /// Resolves a registry source. <paramref name="explicitReference"/> is the
    /// <c>--registry</c> value (path or URL), if any; <paramref name="startDirectory"/>
    /// is where walk-up discovery begins.
    /// </summary>
    /// <exception cref="FileNotFoundException">An explicit path does not exist.</exception>
    /// <exception cref="FormatException">The registry JSON is malformed.</exception>
    /// <exception cref="HttpRequestException">An HTTP registry could not be fetched.</exception>
    /// <exception cref="TaskCanceledException">An HTTP registry request timed out.</exception>
    public static IRegistrySource Resolve(string? explicitReference, string startDirectory)
    {
        var reference = explicitReference;
        if (string.IsNullOrWhiteSpace(reference))
        {
            reference = Environment.GetEnvironmentVariable(EnvironmentVariable);
        }

        if (!string.IsNullOrWhiteSpace(reference))
        {
            if (HttpRegistrySource.IsHttpUrl(reference))
            {
                return HttpRegistrySource.Download(new Uri(reference, UriKind.Absolute));
            }

            if (!File.Exists(reference))
            {
                throw new FileNotFoundException($"Registry '{reference}' does not exist.", reference);
            }

            return new FileSystemRegistrySource(reference);
        }

        var discovered = RegistryLoader.Find(startDirectory);
        return discovered is not null
            ? new FileSystemRegistrySource(discovered)
            : EmbeddedRegistrySource.Instance;
    }
}
