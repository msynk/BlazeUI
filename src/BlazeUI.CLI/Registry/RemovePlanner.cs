namespace BlazeUI.Cli.Registry;

/// <summary>What <c>blaze remove</c> decided for a single file.</summary>
public enum RemoveAction
{
    /// <summary>The file will be (or was) deleted.</summary>
    Remove,

    /// <summary>Kept: another still-installed registry item also declares this file.</summary>
    KeepShared,

    /// <summary>Kept: the file no longer matches the registry (or cannot be verified) and <c>--force</c> was not given.</summary>
    KeepModified,

    /// <summary>The file was not present to begin with.</summary>
    AlreadyAbsent,
}

/// <summary>One file's removal decision, with a human-readable reason.</summary>
public sealed record RemoveEntry(string Target, RemoveAction Action, string Reason);

/// <summary>
/// Plans and applies <c>blaze remove</c>: deletes a vendored item's files, but
/// never files still used by other installed items, and never locally modified
/// files unless forced.
/// </summary>
public static class RemovePlanner
{
    /// <summary>Builds the removal plan for the registry item <paramref name="name"/>.</summary>
    /// <exception cref="KeyNotFoundException"><paramref name="name"/> is not in the registry.</exception>
    public static IReadOnlyList<RemoveEntry> Plan(
        IRegistrySource source,
        string projectDirectory,
        string name,
        bool force = false)
    {
        ArgumentNullException.ThrowIfNull(source);

        var registry = source.Registry;
        var item = registry.Items.FirstOrDefault(
                i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Registry item '{name}' was not found.");

        // Abort up front if the item being removed declares an unsafe target, so
        // File.Delete never runs against a path outside the project directory.
        foreach (var file in item.Files)
        {
            SafePath.ResolveWithin(projectDirectory, file.Target, item.Name);
        }

        var manifest = ManifestStore.Load(projectDirectory);

        var removalTargets = new HashSet<string>(
            item.Files.Select(f => ManifestStore.NormalizeTarget(f.Target)),
            StringComparer.OrdinalIgnoreCase);

        // A target is shared when another registry item declares it AND that item
        // is still installed, judged by files it does not share with the one being
        // removed (so removing 'formfield' won't be blocked by 'input' if input's
        // only surviving file would be the shared FormFieldContext.cs).
        var sharedWith = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var other in registry.Items)
        {
            if (string.Equals(other.Name, item.Name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var stillInstalled = other.Files.Any(f =>
                !removalTargets.Contains(ManifestStore.NormalizeTarget(f.Target))
                && SafePath.TryResolveWithin(projectDirectory, f.Target, out var otherPath)
                && File.Exists(otherPath));
            if (!stillInstalled)
            {
                continue;
            }

            foreach (var file in other.Files)
            {
                var normalized = ManifestStore.NormalizeTarget(file.Target);
                if (removalTargets.Contains(normalized))
                {
                    sharedWith.TryAdd(normalized, other.Name);
                }
            }
        }

        var entries = new List<RemoveEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in item.Files)
        {
            var normalized = ManifestStore.NormalizeTarget(file.Target);
            if (!seen.Add(normalized))
            {
                continue;
            }

            var fullPath = SafePath.ResolveWithin(projectDirectory, file.Target, item.Name);
            if (!File.Exists(fullPath))
            {
                entries.Add(new RemoveEntry(file.Target, RemoveAction.AlreadyAbsent, "not present"));
                continue;
            }

            if (sharedWith.TryGetValue(normalized, out var otherItem))
            {
                entries.Add(new RemoveEntry(file.Target, RemoveAction.KeepShared, $"still used by '{otherItem}'"));
                continue;
            }

            var localContent = File.ReadAllText(fullPath);
            var registryContent = source.ReadFile(file.Source);

            // Pristine when it still matches the registry (ignoring EOL noise) or
            // its recorded install hash - either way it is safe to delete.
            var matchesRegistry = registryContent is not null
                && NormalizeEol(localContent) == NormalizeEol(registryContent);
            var matchesManifestBaseline = manifest.TryGetValue(normalized, out var installedHash)
                && ManifestStore.Hash(localContent) == installedHash;

            if (matchesRegistry || matchesManifestBaseline)
            {
                entries.Add(new RemoveEntry(file.Target, RemoveAction.Remove, "matches the registry"));
            }
            else if (force)
            {
                entries.Add(new RemoveEntry(file.Target, RemoveAction.Remove, "removed despite local changes (--force)"));
            }
            else
            {
                var reason = registryContent is null
                    ? "cannot be verified against the registry - re-run with --force to delete"
                    : "modified locally - re-run with --force to delete";
                entries.Add(new RemoveEntry(file.Target, RemoveAction.KeepModified, reason));
            }
        }

        return entries;
    }

    /// <summary>Deletes the planned files and updates the install manifest.</summary>
    public static void Apply(IEnumerable<RemoveEntry> plan, string projectDirectory)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var manifest = ManifestStore.Load(projectDirectory);
        var manifestChanged = false;

        foreach (var entry in plan)
        {
            if (entry.Action != RemoveAction.Remove)
            {
                continue;
            }

            // Re-validate at the delete site: never call File.Delete on a path
            // that resolves outside the project directory.
            var fullPath = SafePath.ResolveWithin(projectDirectory, entry.Target);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            manifestChanged |= manifest.Remove(ManifestStore.NormalizeTarget(entry.Target));
        }

        if (manifestChanged)
        {
            ManifestStore.Save(projectDirectory, manifest);
        }
    }

    private static string NormalizeEol(string content)
        => content.Replace("\r\n", "\n", StringComparison.Ordinal);
}
