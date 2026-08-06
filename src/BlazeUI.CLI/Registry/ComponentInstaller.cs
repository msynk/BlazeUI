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

    /// <summary>An existing file was amended (missing <c>@using</c> lines appended).</summary>
    Updated,

    /// <summary>The registry pointed at a source file that does not exist.</summary>
    MissingSource,
}

/// <summary>The result of copying one registry file.</summary>
public sealed record InstallOutcome(string Target, InstallStatus Status);

/// <summary>Copies registry source files into a consumer project - the "you own it" model.</summary>
public static class ComponentInstaller
{
    /// <summary>The Razor imports file written next to vendored components.</summary>
    public const string ImportsFileName = "_Imports.razor";

    // The @using directives every vendored component may rely on. In the library
    // they come from each package's _Imports.razor, which is not copied; without
    // them the vendored .razor files do not compile. Derived from
    // src/BlazeUI.Components/_Imports.razor (framework namespaces are always
    // resolvable in a Blazor app; BlazeUI.* ones are emitted only when the
    // project can actually resolve them - see ComposeImports).
    private static readonly string[] FrameworkUsings =
    [
        "System.Net.Http",
        "Microsoft.AspNetCore.Components",
        "Microsoft.AspNetCore.Components.Forms",
        "Microsoft.AspNetCore.Components.Routing",
        "Microsoft.AspNetCore.Components.Web",
        "Microsoft.AspNetCore.Components.Web.Virtualization",
        "Microsoft.JSInterop",
    ];

    // BlazeUI packages whose namespaces components may reference. When the
    // consumer project references one of these, its namespace is safe to import
    // even if no vendored file declares it.
    private static readonly string[] ReferencablePackages =
    [
        "BlazeUI.Core",
        "BlazeUI.Components",
        "BlazeUI.Icons",
        "BlazeUI.Blocks",
        "BlazeUI.Charts",
        "BlazeUI.DataGrid",
        "BlazeUI.Motion",
    ];

    /// <summary>
    /// Builds the canonical <c>_Imports.razor</c> content for a vendored folder.
    /// The <c>@namespace</c> directive keeps every class generated in the folder
    /// (including the imports class itself) inside <c>BlazeUI.*</c> - otherwise the
    /// app's folder-derived namespace (e.g. <c>MyApp.Components.BlazeUI</c>) would
    /// shadow the <c>BlazeUI</c> root namespace and break name resolution. Only
    /// <paramref name="blazeNamespaces"/> that resolve in the consumer project are
    /// passed in, so the file never breaks the build; plain (non-<c>global::</c>)
    /// directives let Razor deduplicate them against the app's own imports.
    /// </summary>
    public static string ComposeImports(IEnumerable<string> blazeNamespaces)
    {
        ArgumentNullException.ThrowIfNull(blazeNamespaces);

        var lines = new List<string> { "@namespace BlazeUI.Components" };
        lines.AddRange(FrameworkUsings
            .Concat(blazeNamespaces.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            .Select(ns => "@using " + ns));
        return string.Join('\n', lines) + "\n";
    }

    /// <summary>
    /// Copies the files of <paramref name="items"/> from <paramref name="source"/> into
    /// <paramref name="targetDirectory"/>. Shared files (referenced by multiple items) are
    /// copied once. Folders receiving <c>.razor</c> files also get an
    /// <see cref="ImportsFileName"/> with the required <c>@using</c> directives
    /// (written once - an existing, user-modified one is only replaced with <paramref name="force"/>).
    /// </summary>
    /// <param name="items">Items to install, in dependency-first order.</param>
    /// <param name="source">Where the registry's source files are read from.</param>
    /// <param name="targetDirectory">The consumer project directory.</param>
    /// <param name="force">Overwrite existing files instead of skipping them.</param>
    /// <param name="dryRun">Compute outcomes without touching the filesystem.</param>
    public static IReadOnlyList<InstallOutcome> Install(
        IEnumerable<RegistryItem> items,
        IRegistrySource source,
        string targetDirectory,
        bool force = false,
        bool dryRun = false)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(source);

        // Materialize so the plan can be validated up front and then iterated.
        var itemList = items as IReadOnlyList<RegistryItem> ?? [.. items];

        // Validate every target before touching the filesystem: a single unsafe
        // path aborts the whole install so no partial writes escape the project.
        var rootFull = Path.GetFullPath(targetDirectory);
        foreach (var item in itemList)
        {
            foreach (var file in item.Files)
            {
                SafePath.ResolveWithin(rootFull, file.Target, item.Name);
            }
        }

        var outcomes = new List<InstallOutcome>();
        var handled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var razorDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var vendoredNamespaces = new HashSet<string>(StringComparer.Ordinal);
        var manifest = ManifestStore.Load(targetDirectory);
        var manifestChanged = false;

        foreach (var item in itemList)
        {
            foreach (var file in item.Files)
            {
                var destination = SafePath.ResolveWithin(rootFull, file.Target, item.Name);
                if (!handled.Add(destination))
                {
                    continue; // already copied via another item (e.g. a shared Size.cs)
                }

                var content = source.ReadFile(file.Source);
                if (content is null)
                {
                    outcomes.Add(new InstallOutcome(file.Target, InstallStatus.MissingSource));
                    continue;
                }

                // Vendored .razor files need the imports file even when the copy
                // itself is skipped, so note the folder before the force check.
                if (file.Target.EndsWith(".razor", StringComparison.OrdinalIgnoreCase))
                {
                    razorDirectories.Add(DirectoryOf(file.Target));
                }

                CollectDeclaredNamespaces(content, vendoredNamespaces);

                var exists = File.Exists(destination);
                if (exists && !force)
                {
                    outcomes.Add(new InstallOutcome(file.Target, InstallStatus.Skipped));
                    continue;
                }

                if (!dryRun)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    File.WriteAllText(destination, content);
                    manifest[ManifestStore.NormalizeTarget(file.Target)] = ManifestStore.Hash(content);
                    manifestChanged = true;
                }

                outcomes.Add(new InstallOutcome(file.Target, exists ? InstallStatus.Overwritten : InstallStatus.Copied));
            }
        }

        CollectProjectPackageNamespaces(targetDirectory, vendoredNamespaces);

        foreach (var directory in razorDirectories.Order(StringComparer.OrdinalIgnoreCase))
        {
            var usings = new HashSet<string>(vendoredNamespaces, StringComparer.Ordinal);
            CollectFolderNamespaces(Path.Combine(targetDirectory, directory), usings);

            var outcome = EnsureImports(directory, targetDirectory, usings, force, dryRun);
            if (outcome is not null)
            {
                outcomes.Add(outcome);
            }
        }

        if (!dryRun && manifestChanged)
        {
            ManifestStore.Save(targetDirectory, manifest);
        }

        return outcomes;
    }

    private static InstallOutcome? EnsureImports(
        string directory,
        string targetDirectory,
        IReadOnlyCollection<string> blazeNamespaces,
        bool force,
        bool dryRun)
    {
        var relative = directory.Length == 0 ? ImportsFileName : directory + "/" + ImportsFileName;
        var fullPath = SafePath.ResolveWithin(targetDirectory, relative);
        var canonical = ComposeImports(blazeNamespaces);

        if (!File.Exists(fullPath))
        {
            if (!dryRun)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                File.WriteAllText(fullPath, canonical);
            }

            return new InstallOutcome(relative, InstallStatus.Copied);
        }

        var existing = File.ReadAllText(fullPath);
        if (force && existing != canonical)
        {
            if (!dryRun)
            {
                File.WriteAllText(fullPath, canonical);
            }

            return new InstallOutcome(relative, InstallStatus.Overwritten);
        }

        // Merge, never clobber: keep the user's file and only append @using
        // lines that are required but absent (idempotent on re-installs). The
        // @namespace directive is mandatory (without it the folder-derived
        // namespace shadows BlazeUI.*), so it is added when missing too.
        var present = new HashSet<string>(StringComparer.Ordinal);
        var hasNamespace = false;
        foreach (var line in EnumerateLines(existing))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("@using ", StringComparison.Ordinal))
            {
                present.Add(CanonicalUsing(trimmed["@using ".Length..]));
            }
            else if (trimmed.Equals("@namespace BlazeUI.Components", StringComparison.Ordinal))
            {
                hasNamespace = true;
            }
        }

        var missing = FrameworkUsings
            .Concat(blazeNamespaces.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
            .Where(ns => !present.Contains(ns))
            .Select(ns => "@using " + ns)
            .ToList();

        if (missing.Count == 0 && hasNamespace)
        {
            return null; // everything needed is already there - stay quiet
        }

        if (!dryRun)
        {
            // Append using the file's own line ending so we do not mix EOLs.
            var newline = DetectNewline(existing);
            var builder = new System.Text.StringBuilder();

            // Ensure @namespace leads the file when it is absent.
            if (!hasNamespace)
            {
                builder.Append("@namespace BlazeUI.Components").Append(newline);
            }

            builder.Append(existing);
            if (missing.Count > 0)
            {
                if (existing.Length != 0 && !existing.EndsWith('\n'))
                {
                    builder.Append(newline);
                }

                builder.Append(string.Join(newline, missing)).Append(newline);
            }

            File.WriteAllText(fullPath, builder.ToString());
        }

        return new InstallOutcome(relative, InstallStatus.Updated);
    }

    // "global::BlazeUI.Icons;" and "BlazeUI.Icons" are the same import.
    private static string CanonicalUsing(string directive)
    {
        var ns = directive.Trim().TrimEnd(';').Trim();
        return ns.StartsWith("global::", StringComparison.Ordinal) ? ns["global::".Length..] : ns;
    }

    // Namespaces declared by a vendored source file (@namespace in .razor,
    // namespace declarations in .cs). Only BlazeUI.* ones matter for imports.
    private static void CollectDeclaredNamespaces(string content, HashSet<string> found)
    {
        foreach (var line in EnumerateLines(content))
        {
            var trimmed = line.Trim();
            string? declared = null;
            if (trimmed.StartsWith("@namespace ", StringComparison.Ordinal))
            {
                declared = trimmed["@namespace ".Length..];
            }
            else if (trimmed.StartsWith("namespace ", StringComparison.Ordinal))
            {
                declared = trimmed["namespace ".Length..];
            }

            if (declared is null)
            {
                continue;
            }

            var end = 0;
            while (end < declared.Length && (char.IsLetterOrDigit(declared[end]) || declared[end] is '.' or '_'))
            {
                end++;
            }

            var ns = declared[..end];
            if (ns.StartsWith("BlazeUI.", StringComparison.Ordinal))
            {
                found.Add(ns);
            }
        }
    }

    // Namespaces provided by files already vendored into the folder (earlier installs).
    private static void CollectFolderNamespaces(string folder, HashSet<string> found)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                CollectDeclaredNamespaces(File.ReadAllText(file), found);
            }
        }
    }

    // Namespaces provided by BlazeUI packages the consumer project references.
    private static void CollectProjectPackageNamespaces(string targetDirectory, HashSet<string> found)
    {
        if (!Directory.Exists(targetDirectory))
        {
            return;
        }

        foreach (var csproj in Directory.EnumerateFiles(targetDirectory, "*.csproj"))
        {
            var content = File.ReadAllText(csproj);
            foreach (var package in ReferencablePackages)
            {
                if (!Doctor.ProjectInspector.ReferencesPackageOrProject(content, package))
                {
                    continue;
                }

                found.Add(package);
                if (package == "BlazeUI.Core")
                {
                    found.Add("BlazeUI.Core.Theming");
                }
            }
        }
    }

    private static string[] EnumerateLines(string content)
        => content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');

    // Matches whatever line ending the existing file already uses so appended
    // lines do not introduce a mixed CRLF/LF file.
    private static string DetectNewline(string content)
        => content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

    private static string DirectoryOf(string target)
    {
        var normalized = ManifestStore.NormalizeTarget(target);
        var lastSlash = normalized.LastIndexOf('/');
        return lastSlash < 0 ? string.Empty : normalized[..lastSlash];
    }
}
