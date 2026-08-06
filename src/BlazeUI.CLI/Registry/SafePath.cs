namespace BlazeUI.Cli.Registry;

/// <summary>
/// Thrown when a registry-supplied path (a file <c>target</c> or an HTTP
/// <c>source</c>) would escape the directory it is resolved against. Callers
/// abort the whole operation so no file is written or deleted outside the
/// project - see <see cref="SafePath"/>.
/// </summary>
public sealed class UnsafeRegistryPathException : Exception
{
    /// <summary>Creates the exception with a human-readable <paramref name="message"/>.</summary>
    public UnsafeRegistryPathException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// The single choke point that turns a registry-supplied, root-relative path
/// into a real filesystem path. It refuses absolute targets and any <c>..</c>
/// escape so a hostile registry can never make <c>blaze</c> write to (or delete
/// from) somewhere outside the project it is operating on. Every code path that
/// combines a project/target root with a registry <c>target</c> must go through
/// here.
/// </summary>
public static class SafePath
{
    /// <summary>
    /// Resolves <paramref name="target"/> against <paramref name="rootDirectory"/>,
    /// returning the absolute path only when it stays inside the root.
    /// </summary>
    /// <param name="rootDirectory">The project/target root the target is relative to.</param>
    /// <param name="target">A registry-relative target (e.g. <c>Components/BlazeUI/Button.razor</c>).</param>
    /// <param name="itemName">Optional registry item name, used only to enrich the error message.</param>
    /// <exception cref="UnsafeRegistryPathException">The target is absolute or escapes the root.</exception>
    public static string ResolveWithin(string rootDirectory, string target, string? itemName = null)
    {
        if (!TryResolveWithin(rootDirectory, target, out var fullPath))
        {
            var origin = itemName is null ? string.Empty : $" declared by registry item '{itemName}'";
            throw new UnsafeRegistryPathException(
                $"Refusing unsafe target path '{target}'{origin}: it is absolute or escapes the project directory "
                + $"'{Path.GetFullPath(rootDirectory)}'. Aborting so nothing is written or deleted outside the project.");
        }

        return fullPath;
    }

    /// <summary>
    /// Attempts to resolve <paramref name="target"/> against
    /// <paramref name="rootDirectory"/>. Returns <see langword="false"/> (rather
    /// than throwing) when the target is absolute or escapes the root - used for
    /// best-effort existence probes that should simply ignore unsafe entries.
    /// </summary>
    public static bool TryResolveWithin(string rootDirectory, string target, out string fullPath)
    {
        fullPath = string.Empty;

        if (string.IsNullOrWhiteSpace(target))
        {
            return false;
        }

        // Treat both slash flavours as separators so "..\\..\\evil" is caught on
        // every platform (on Linux "\" is otherwise a legal filename character).
        var normalized = target.Replace('\\', '/');

        // Reject anything that is (or looks) absolute: "/etc/passwd", "C:/tmp",
        // a bare drive ("C:"), or a UNC path ("//server/share").
        if (Path.IsPathRooted(normalized) || LooksAbsolute(normalized))
        {
            return false;
        }

        var rootFull = Path.GetFullPath(rootDirectory);

        string combinedFull;
        try
        {
            combinedFull = Path.GetFullPath(Path.Combine(rootFull, normalized));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }

        // Primary check: the path from the root to the resolved target must not
        // climb out of the root (no "..") and must not itself be rooted.
        var relative = Path.GetRelativePath(rootFull, combinedFull);
        if (relative == ".."
            || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal)
            || Path.IsPathRooted(relative))
        {
            return false;
        }

        // Belt-and-suspenders: the resolved path must sit under the root prefix.
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var rootWithSeparator = rootFull.EndsWith(Path.DirectorySeparatorChar)
            ? rootFull
            : rootFull + Path.DirectorySeparatorChar;
        if (!combinedFull.Equals(rootFull, comparison)
            && !combinedFull.StartsWith(rootWithSeparator, comparison))
        {
            return false;
        }

        fullPath = combinedFull;
        return true;
    }

    // Windows-style absolute forms that Path.IsPathRooted misses when running on
    // a non-Windows host (so a "C:/tmp/evil.txt" target is rejected everywhere).
    private static bool LooksAbsolute(string normalizedForwardSlash)
    {
        if (normalizedForwardSlash.StartsWith("//", StringComparison.Ordinal))
        {
            return true; // UNC "//server/share"
        }

        return normalizedForwardSlash.Length >= 2
            && char.IsLetter(normalizedForwardSlash[0])
            && normalizedForwardSlash[1] == ':'; // drive-qualified "C:..." / "C:/..."
    }
}
