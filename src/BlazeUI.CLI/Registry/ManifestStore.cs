using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BlazeUI.Cli.Registry;

/// <summary>
/// The per-project install manifest: a map of vendored target path to the
/// SHA-256 of the content that was installed. It lets <c>blaze diff</c> tell a
/// local edit apart from an upstream registry change. Absence of the manifest
/// (or of an entry) is always tolerated - it only improves diff precision.
/// </summary>
public static class ManifestStore
{
    /// <summary>The manifest file name, stored in the project root.</summary>
    public const string FileName = ".blazeui-manifest.json";

    /// <summary>Loads the manifest for <paramref name="projectDirectory"/> (empty when absent or unreadable).</summary>
    public static Dictionary<string, string> Load(string projectDirectory)
    {
        var path = Path.Combine(projectDirectory, FileName);
        if (!File.Exists(path))
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            var parsed = JsonSerializer.Deserialize(
                File.ReadAllText(path), RegistryJsonContext.Default.DictionaryStringString);
            return parsed is null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : Sanitize(parsed, projectDirectory);
        }
        catch (JsonException ex)
        {
            // A corrupt manifest only degrades diff/remove precision, so we carry
            // on with an empty baseline - but never silently. Warn, and keep the
            // last-write-wins behaviour (a later Save simply overwrites it).
            Console.Error.WriteLine(
                $"Warning: ignoring corrupt install manifest '{path}' ({ex.Message}). Treating it as empty.");
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        catch (IOException)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    // Drops any stored path that would resolve outside the project directory, so
    // a tampered manifest can never steer a delete/write off-project.
    private static Dictionary<string, string> Sanitize(
        IReadOnlyDictionary<string, string> parsed, string projectDirectory)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in parsed)
        {
            if (SafePath.TryResolveWithin(projectDirectory, key, out _))
            {
                result[key] = value;
            }
            else
            {
                Console.Error.WriteLine(
                    $"Warning: ignoring unsafe manifest entry '{key}' (escapes the project directory).");
            }
        }

        return result;
    }

    /// <summary>Writes the manifest (or deletes it when <paramref name="entries"/> is empty).</summary>
    public static void Save(string projectDirectory, Dictionary<string, string> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var path = Path.Combine(projectDirectory, FileName);
        if (entries.Count == 0)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return;
        }

        Directory.CreateDirectory(projectDirectory);
        var sorted = new SortedDictionary<string, string>(entries, StringComparer.Ordinal);
        File.WriteAllText(path, JsonSerializer.Serialize(
            new Dictionary<string, string>(sorted), RegistryJsonContext.Default.DictionaryStringString));
    }

    /// <summary>The SHA-256 of <paramref name="content"/> as uppercase hex.</summary>
    public static string Hash(string content)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    /// <summary>Canonical ("/"-separated) form of a target path, used as the manifest key.</summary>
    public static string NormalizeTarget(string target) => target.Replace('\\', '/');
}
