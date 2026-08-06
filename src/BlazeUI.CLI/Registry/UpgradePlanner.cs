namespace BlazeUI.Cli.Registry;

/// <summary>The state of a vendored file relative to the registry source.</summary>
public enum UpgradeStatus
{
    /// <summary>The project file matches the registry source.</summary>
    UpToDate,

    /// <summary>The project file differs from the registry source.</summary>
    Outdated,

    /// <summary>A file the item declares is missing from the project.</summary>
    Missing,
}

/// <summary>A single file's upgrade assessment.</summary>
public sealed record UpgradeEntry(string Item, string Target, string Source, UpgradeStatus Status);

/// <summary>
/// Compares the components already vendored into a project against the registry
/// source, so <c>blaze upgrade</c> can re-sync them (respecting local edits).
/// </summary>
public static class UpgradePlanner
{
    /// <summary>
    /// Builds an upgrade plan. An item counts as "installed" if at least one of
    /// its target files exists in <paramref name="projectDirectory"/>.
    /// </summary>
    public static IReadOnlyList<UpgradeEntry> Plan(IRegistrySource source, string projectDirectory)
    {
        ArgumentNullException.ThrowIfNull(source);

        var entries = new List<UpgradeEntry>();

        foreach (var item in source.Registry.Items)
        {
            var installed = item.Files.Any(f =>
                SafePath.TryResolveWithin(projectDirectory, f.Target, out var probe) && File.Exists(probe));
            if (!installed)
            {
                continue;
            }

            foreach (var file in item.Files)
            {
                // Abort the whole plan if an installed item declares an unsafe
                // target: upgrade --apply would otherwise write outside the project.
                var destination = SafePath.ResolveWithin(projectDirectory, file.Target, item.Name);

                UpgradeStatus status;
                if (!File.Exists(destination))
                {
                    status = UpgradeStatus.Missing;
                }
                else
                {
                    var sourceContent = source.ReadFile(file.Source);
                    status = sourceContent is null || NormalizeEol(File.ReadAllText(destination)) == NormalizeEol(sourceContent)
                        ? UpgradeStatus.UpToDate
                        : UpgradeStatus.Outdated;
                }

                entries.Add(new UpgradeEntry(item.Name, file.Target, file.Source, status));
            }
        }

        return entries;
    }

    private static string NormalizeEol(string content)
        => content.Replace("\r\n", "\n", StringComparison.Ordinal);
}
