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
    public static IReadOnlyList<UpgradeEntry> Plan(
        ComponentRegistry registry,
        string sourceRoot,
        string projectDirectory)
    {
        ArgumentNullException.ThrowIfNull(registry);

        var entries = new List<UpgradeEntry>();

        foreach (var item in registry.Items)
        {
            var installed = item.Files.Any(f => File.Exists(Path.Combine(projectDirectory, f.Target)));
            if (!installed)
            {
                continue;
            }

            foreach (var file in item.Files)
            {
                var destination = Path.Combine(projectDirectory, file.Target);
                var source = Path.Combine(sourceRoot, file.Source);

                UpgradeStatus status;
                if (!File.Exists(destination))
                {
                    status = UpgradeStatus.Missing;
                }
                else if (!File.Exists(source) || File.ReadAllText(destination) == File.ReadAllText(source))
                {
                    status = UpgradeStatus.UpToDate;
                }
                else
                {
                    status = UpgradeStatus.Outdated;
                }

                entries.Add(new UpgradeEntry(item.Name, file.Target, file.Source, status));
            }
        }

        return entries;
    }
}
