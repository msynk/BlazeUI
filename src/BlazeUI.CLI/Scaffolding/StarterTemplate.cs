using System.Reflection;

namespace BlazeUI.Cli.Scaffolding;

/// <summary>
/// Materializes the embedded starter-app templates into a map of
/// (relative output path → file content), substituting the project name.
/// </summary>
public static class StarterTemplate
{
    /// <summary>The placeholder replaced with the project name in paths and content.</summary>
    public const string Token = "__NAME__";

    private const string Prefix = "starter/";
    private const string Suffix = ".tmpl";

    /// <summary>
    /// Builds the starter file set for a project named <paramref name="projectName"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Build(string projectName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);

        var assembly = typeof(StarterTemplate).Assembly;
        var files = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            var normalized = resourceName.Replace('\\', '/');
            if (!normalized.StartsWith(Prefix, StringComparison.Ordinal) ||
                !normalized.EndsWith(Suffix, StringComparison.Ordinal))
            {
                continue;
            }

            var content = ReadResource(assembly, resourceName).Replace(Token, projectName, StringComparison.Ordinal);

            var relativePath = normalized[Prefix.Length..^Suffix.Length]
                .Replace(Token, projectName, StringComparison.Ordinal);

            files[relativePath] = content;
        }

        return files;
    }

    private static string ReadResource(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded template '{resourceName}' could not be read.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
