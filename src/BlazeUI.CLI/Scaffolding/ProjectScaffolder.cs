namespace BlazeUI.Cli.Scaffolding;

/// <summary>Writes a materialized template file set to disk.</summary>
public static class ProjectScaffolder
{
    /// <summary>
    /// Writes <paramref name="files"/> (relative path → content) under
    /// <paramref name="targetDirectory"/>, creating directories as needed.
    /// </summary>
    /// <exception cref="IOException">The target directory is non-empty and <paramref name="force"/> is false.</exception>
    public static IReadOnlyList<string> Write(
        string targetDirectory,
        IReadOnlyDictionary<string, string> files,
        bool force = false)
    {
        if (Directory.Exists(targetDirectory) &&
            Directory.EnumerateFileSystemEntries(targetDirectory).Any() &&
            !force)
        {
            throw new IOException(
                $"Directory '{targetDirectory}' is not empty. Use --force to scaffold into it anyway.");
        }

        var written = new List<string>(files.Count);
        foreach (var (relativePath, content) in files)
        {
            // Even template-derived paths go through the shared sanitizer so a
            // scaffold can never escape the target directory.
            var fullPath = Registry.SafePath.ResolveWithin(targetDirectory, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, content);
            written.Add(relativePath.Replace('\\', '/'));
        }

        written.Sort(StringComparer.Ordinal);
        return written;
    }
}
