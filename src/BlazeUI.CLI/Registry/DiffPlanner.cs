namespace BlazeUI.Cli.Registry;

/// <summary>The state of a vendored file for <c>blaze diff</c>.</summary>
public enum DiffStatus
{
    /// <summary>The project file matches the registry source.</summary>
    UpToDate,

    /// <summary>The file was edited locally after installation (per the install manifest).</summary>
    Modified,

    /// <summary>The registry source changed since installation (the local copy is untouched or the baseline is unknown).</summary>
    Outdated,

    /// <summary>A file the item declares is missing from the project.</summary>
    Missing,
}

/// <summary>
/// One file's diff assessment. <see cref="AddedLines"/>/<see cref="RemovedLines"/>
/// describe what syncing to the registry would change: lines the registry adds
/// and lines of the local file it drops.
/// </summary>
public sealed record DiffEntry(string Item, string Target, DiffStatus Status, int AddedLines, int RemovedLines);

/// <summary>
/// Computes per-file diff status for vendored items, distinguishing local edits
/// from upstream registry changes via the install manifest (when present).
/// </summary>
public static class DiffPlanner
{
    /// <summary>
    /// Plans a diff for <paramref name="itemName"/> (or every installed item when
    /// <see langword="null"/>). Like <see cref="UpgradePlanner"/>, an item counts
    /// as installed when at least one of its target files exists.
    /// </summary>
    /// <exception cref="KeyNotFoundException"><paramref name="itemName"/> is not in the registry.</exception>
    public static IReadOnlyList<DiffEntry> Plan(IRegistrySource source, string projectDirectory, string? itemName = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        IEnumerable<RegistryItem> items;
        if (itemName is not null)
        {
            var item = source.Registry.Items.FirstOrDefault(
                    i => string.Equals(i.Name, itemName, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException($"Registry item '{itemName}' was not found.");
            items = [item];
        }
        else
        {
            items = source.Registry.Items.Where(
                i => i.Files.Any(f =>
                    SafePath.TryResolveWithin(projectDirectory, f.Target, out var probe) && File.Exists(probe)));
        }

        var manifest = ManifestStore.Load(projectDirectory);
        var entries = new List<DiffEntry>();

        foreach (var item in items)
        {
            foreach (var file in item.Files)
            {
                entries.Add(Assess(source, projectDirectory, manifest, item.Name, file));
            }
        }

        return entries;
    }

    private static DiffEntry Assess(
        IRegistrySource source,
        string projectDirectory,
        Dictionary<string, string> manifest,
        string itemName,
        RegistryFile file)
    {
        var destination = SafePath.ResolveWithin(projectDirectory, file.Target, itemName);
        var registryContent = source.ReadFile(file.Source);

        if (!File.Exists(destination))
        {
            var incoming = registryContent is null ? 0 : Lines(registryContent).Count;
            return new DiffEntry(itemName, file.Target, DiffStatus.Missing, incoming, 0);
        }

        var localContent = File.ReadAllText(destination);
        if (registryContent is null || Lines(localContent).SequenceEqual(Lines(registryContent)))
        {
            // An unreadable source cannot be compared - treat as current, like upgrade does.
            return new DiffEntry(itemName, file.Target, DiffStatus.UpToDate, 0, 0);
        }

        var (added, removed) = LineDelta(registryContent, localContent);

        // With a manifest baseline we can attribute the change: a local file that
        // no longer matches its install hash was edited here; otherwise upstream moved.
        var status = manifest.TryGetValue(ManifestStore.NormalizeTarget(file.Target), out var installedHash)
            && ManifestStore.Hash(localContent) != installedHash
                ? DiffStatus.Modified
                : DiffStatus.Outdated;

        return new DiffEntry(itemName, file.Target, status, added, removed);
    }

    // Multiset line difference - order-insensitive but dependency-free and O(n).
    private static (int Added, int Removed) LineDelta(string registryContent, string localContent)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in Lines(registryContent))
        {
            counts[line] = counts.TryGetValue(line, out var n) ? n + 1 : 1;
        }

        var removed = 0;
        foreach (var line in Lines(localContent))
        {
            if (counts.TryGetValue(line, out var n) && n > 0)
            {
                counts[line] = n - 1;
            }
            else
            {
                removed++;
            }
        }

        var added = counts.Values.Where(n => n > 0).Sum();
        return (added, removed);
    }

    private static List<string> Lines(string content)
        => [.. content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')];
}
