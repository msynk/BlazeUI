namespace BlazeUI.Cli.Registry;

/// <summary>What happened to a single file during an install.</summary>
public enum InstallStatus
{
    /// <summary>The file was newly written.</summary>
    Copied,

    /// <summary>An existing file was replaced (with <c>--force</c>).</summary>
    Overwritten,

    /// <summary>An existing file was left untouched.</summary>
    Skipped,

    /// <summary>The registry pointed at a source file that does not exist.</summary>
    MissingSource,
}

/// <summary>The result of copying one registry file.</summary>
public sealed record InstallOutcome(string Target, InstallStatus Status);

/// <summary>Copies registry source files into a consumer project - the "you own it" model.</summary>
public static class ComponentInstaller
{
    /// <summary>
    /// Copies the files of <paramref name="items"/> from <paramref name="sourceRoot"/> into
    /// <paramref name="targetDirectory"/>. Shared files (referenced by multiple items) are copied once.
    /// </summary>
    /// <param name="items">Items to install, in dependency-first order.</param>
    /// <param name="sourceRoot">Directory the registry's source paths are relative to.</param>
    /// <param name="targetDirectory">The consumer project directory.</param>
    /// <param name="force">Overwrite existing files instead of skipping them.</param>
    /// <param name="dryRun">Compute outcomes without touching the filesystem.</param>
    public static IReadOnlyList<InstallOutcome> Install(
        IEnumerable<RegistryItem> items,
        string sourceRoot,
        string targetDirectory,
        bool force = false,
        bool dryRun = false)
    {
        ArgumentNullException.ThrowIfNull(items);

        var outcomes = new List<InstallOutcome>();
        var handled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            foreach (var file in item.Files)
            {
                var destination = Path.GetFullPath(Path.Combine(targetDirectory, file.Target));
                if (!handled.Add(destination))
                {
                    continue; // already copied via another item (e.g. a shared Size.cs)
                }

                var source = Path.GetFullPath(Path.Combine(sourceRoot, file.Source));
                if (!File.Exists(source))
                {
                    outcomes.Add(new InstallOutcome(file.Target, InstallStatus.MissingSource));
                    continue;
                }

                var exists = File.Exists(destination);
                if (exists && !force)
                {
                    outcomes.Add(new InstallOutcome(file.Target, InstallStatus.Skipped));
                    continue;
                }

                if (!dryRun)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    File.Copy(source, destination, overwrite: true);
                }

                outcomes.Add(new InstallOutcome(file.Target, exists ? InstallStatus.Overwritten : InstallStatus.Copied));
            }
        }

        return outcomes;
    }
}
