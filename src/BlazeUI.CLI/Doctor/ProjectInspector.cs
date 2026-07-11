using System.Text.Json;

namespace BlazeUI.Cli.Doctor;

/// <summary>Builds a <see cref="ProjectSnapshot"/> by reading a project directory.</summary>
public static class ProjectInspector
{
    /// <summary>Inspects <paramref name="directory"/> and produces a snapshot.</summary>
    public static ProjectSnapshot Inspect(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return new ProjectSnapshot();
        }

        var globalJson = Path.Combine(directory, "global.json");
        var hasGlobalJson = File.Exists(globalJson);

        var projectFiles = Directory.EnumerateFiles(directory, "*.csproj")
            .Select(File.ReadAllText)
            .ToList();

        var programPath = Path.Combine(directory, "Program.cs");
        var programContents = File.Exists(programPath) ? File.ReadAllText(programPath) : null;

        var referencesBlazeUI = projectFiles.Any(c => c.Contains("BlazeUI.", StringComparison.Ordinal));

        var tokensPath = Path.Combine(directory, "wwwroot", "blazeui-tokens.css");
        var hasThemeTokens = File.Exists(tokensPath) || referencesBlazeUI;

        var vendorDir = Path.Combine(directory, "Components", "BlazeUI");
        var vendoredCount = Directory.Exists(vendorDir)
            ? Directory.EnumerateFiles(vendorDir, "*.*", SearchOption.AllDirectories)
                .Count(f => f.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)
                    || f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            : 0;

        return new ProjectSnapshot
        {
            HasGlobalJson = hasGlobalJson,
            SdkVersion = hasGlobalJson ? TryReadSdkVersion(globalJson) : null,
            ProjectFiles = projectFiles,
            ProgramContents = programContents,
            HasThemeTokens = hasThemeTokens,
            VendoredComponentCount = vendoredCount,
            ReferencesBlazeUIPackages = referencesBlazeUI,
        };
    }

    // JsonDocument is a reflection-free DOM parser, so this stays trim/AOT clean.
    private static string? TryReadSdkVersion(string globalJsonPath)
    {
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(globalJsonPath));
            if (document.RootElement.TryGetProperty("sdk", out var sdk)
                && sdk.TryGetProperty("version", out var version))
            {
                return version.GetString();
            }
        }
        catch (JsonException)
        {
            // Malformed global.json - treat the version as unknown.
        }
        catch (IOException)
        {
            // Unreadable - treat the version as unknown.
        }

        return null;
    }
}
