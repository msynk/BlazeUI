using System.Reflection;
using BlazeUI.Cli.Doctor;
using BlazeUI.Cli.Registry;
using BlazeUI.Cli.Scaffolding;

namespace BlazeUI.Cli;

/// <summary>
/// Dispatches the top-level <c>blaze</c> verbs. Each verb is a small, testable unit.
/// </summary>
internal static class CommandRouter
{
    // Used only when the assembly carries no informational version attribute.
    private const string FallbackVersion = "0.1.0-dev";

    // The version stamped by the build (InformationalVersion in
    // Directory.Build.props). Reading our own assembly's attributes is AOT-safe.
    private static readonly string Version = GetVersion();

    private static string GetVersion()
    {
        var informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informational))
        {
            return FallbackVersion;
        }

        // Source-linked builds append "+<git-hash>"; the CLI shows the SemVer part.
        var metadataStart = informational.IndexOf('+', StringComparison.Ordinal);
        return metadataStart >= 0 ? informational[..metadataStart] : informational;
    }

    public static int Run(string[] args)
    {
        try
        {
            return Dispatch(args);
        }
        catch (UnsafeRegistryPathException ex)
        {
            // A hostile registry tried to write or delete outside the project.
            Console.Error.WriteLine($"Aborted: {ex.Message}");
            return 1;
        }
        catch (RegistryFetchException ex)
        {
            // A remote registry file could not be fetched (timeout / HTTP error),
            // distinct from a plain 404 that is reported as a missing source.
            Console.Error.WriteLine($"Registry fetch error: {ex.Message}");
            return 1;
        }
    }

    private static int Dispatch(string[] args)
    {
        if (args.Length == 0)
        {
            PrintHelp();
            return 0;
        }

        var verb = args[0];
        var rest = args[1..];

        if (Is(verb, "new")) return New(rest);
        if (Is(verb, "add")) return Add(rest);
        if (Is(verb, "remove", "rm")) return Remove(rest);
        if (Is(verb, "diff")) return Diff(rest);
        if (Is(verb, "list")) return List(rest);
        if (Is(verb, "meta")) return Meta(rest);
        if (Is(verb, "doctor")) return Doctor(rest);
        if (Is(verb, "upgrade")) return Upgrade(rest);
        if (Is(verb, "help", "-h", "--help")) return Ok(PrintHelp);
        if (Is(verb, "version", "-v", "--version")) return Ok(() => Console.WriteLine($"blaze {Version}"));

        return Unknown(verb);
    }

    private static bool Is(string value, params string[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (string.Equals(value, candidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // The components vendored into every new app. `button` pulls in `spinner`;
    // `theme` copies the design tokens into wwwroot.
    private static readonly string[] StarterComponents = ["button", "card", "badge", "input", "theme"];

    /// <summary>
    /// Resolves the registry (explicit --registry, BLAZE_REGISTRY, walk-up
    /// discovery, embedded fallback) and reports failures to stderr.
    /// </summary>
    private static IRegistrySource? OpenRegistry(string? registryReference)
    {
        try
        {
            return RegistryResolver.Resolve(registryReference, Directory.GetCurrentDirectory());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException
            or HttpRequestException or TaskCanceledException or UriFormatException)
        {
            Console.Error.WriteLine($"Registry error: {ex.Message}");
            Console.Error.WriteLine("Pass --registry <path or URL to registry.json>, or set BLAZE_REGISTRY.");
            return null;
        }
    }

    private static int New(string[] args)
    {
        string? name = null;
        string? targetDir = null;
        string? registryPath = null;
        var force = false;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--to") && i + 1 < args.Length) { targetDir = args[++i]; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
            else if (Is(a, "--force")) { force = true; }
            else { name ??= a; }
        }

        if (name is null)
        {
            Console.Error.WriteLine("usage: blaze new <Name> [--to <dir>] [--registry <path|url>] [--force]");
            return 1;
        }

        targetDir ??= name;

        // The starter vendors component source, so a registry is required.
        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        Console.WriteLine($"⚡ Creating a new BlazeUI application '{name}' in {targetDir}");

        try
        {
            var files = StarterTemplate.Build(name);
            ProjectScaffolder.Write(targetDir, files, force);
            Console.WriteLine($"   scaffolded {files.Count} project files");
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }

        // Vendor the starter components (you own them - no BlazeUI package references).
        var plan = ResolveMany(source.Registry, StarterComponents);
        var outcomes = ComponentInstaller.Install(plan, source, targetDir, force: true);
        var copied = outcomes.Count(o => o.Status is InstallStatus.Copied or InstallStatus.Overwritten);
        var missing = outcomes.Count(o => o.Status == InstallStatus.MissingSource);
        Console.WriteLine($"   vendored {copied} component files into Components/BlazeUI + wwwroot");

        Console.WriteLine();
        Console.WriteLine("Next steps:");
        Console.WriteLine($"   cd {targetDir}");
        Console.WriteLine("   dotnet run");

        return missing > 0 ? 1 : 0;
    }

    private static List<RegistryItem> ResolveMany(ComponentRegistry registry, IEnumerable<string> names)
    {
        var ordered = new List<RegistryItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            foreach (var item in DependencyResolver.Resolve(registry, name))
            {
                if (seen.Add(item.Name))
                {
                    ordered.Add(item);
                }
            }
        }

        return ordered;
    }

    private static int Add(string[] args)
    {
        string? name = null;
        var targetDir = ".";
        string? registryPath = null;
        var force = false;
        var dryRun = false;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--to") && i + 1 < args.Length) { targetDir = args[++i]; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
            else if (Is(a, "--force")) { force = true; }
            else if (Is(a, "--dry-run")) { dryRun = true; }
            else { name ??= a; }
        }

        if (name is null)
        {
            Console.Error.WriteLine("usage: blaze add <component> [--to <dir>] [--registry <path|url>] [--force] [--dry-run]");
            return 1;
        }

        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        IReadOnlyList<RegistryItem> plan;
        try
        {
            plan = DependencyResolver.Resolve(source.Registry, name);
        }
        catch (KeyNotFoundException)
        {
            Console.Error.WriteLine($"Unknown component '{name}'. Run 'blaze list --components' to see what's available.");
            return 1;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine($"Registry error: {ex.Message}");
            return 1;
        }

        var deps = plan.Where(i => !string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();

        Console.WriteLine($"⚡ Adding '{name}'{(dryRun ? " (dry run)" : string.Empty)} - you own this code.");
        if (deps.Count > 0)
        {
            Console.WriteLine($"   includes dependencies: {string.Join(", ", deps.Select(d => d.Name))}");
        }

        var outcomes = ComponentInstaller.Install(plan, source, targetDir, force, dryRun);

        foreach (var outcome in outcomes)
        {
            var glyph = outcome.Status switch
            {
                InstallStatus.Copied => "＋",
                InstallStatus.Overwritten => "↻",
                InstallStatus.Skipped => "•",
                InstallStatus.Updated => "±",
                InstallStatus.MissingSource => "✗",
                _ => " ",
            };
            Console.WriteLine($"   {glyph} {outcome.Target}  ({outcome.Status})");
        }

        var missing = outcomes.Count(o => o.Status == InstallStatus.MissingSource);
        var skipped = outcomes.Count(o => o.Status == InstallStatus.Skipped);
        if (skipped > 0)
        {
            Console.WriteLine($"   {skipped} file(s) already existed - re-run with --force to overwrite.");
        }

        return missing > 0 ? 1 : 0;
    }

    private static int List(string[] args)
    {
        var components = false;
        string? registryPath = null;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--components")) { components = true; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
        }

        if (components)
        {
            return ListComponents(registryPath);
        }

        Console.WriteLine("Available BlazeUI packages:");
        foreach (var (id, description) in EcosystemCatalog.Packages)
        {
            Console.WriteLine($"  {id,-22} {description}");
        }

        return 0;
    }

    private static int Meta(string[] args)
    {
        string? outPath = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (Is(args[i], "--out") && i + 1 < args.Length)
            {
                outPath = args[++i];
            }
        }

        var json = BlazeUI.CodeGen.ComponentCatalog.ToJson();

        if (outPath is null)
        {
            Console.WriteLine(json);
        }
        else
        {
            File.WriteAllText(outPath, json);
            Console.WriteLine($"Wrote {BlazeUI.CodeGen.ComponentCatalog.Components.Count} component metadata entries to {outPath}");
        }

        return 0;
    }

    private static int ListComponents(string? registryPath)
    {
        // Same discovery rules as add/new: an explicit --registry wins over
        // searching upward from the current directory (then the embedded fallback).
        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        Console.WriteLine("Installable components (blaze add <name>):");
        foreach (var item in source.Registry.Items)
        {
            Console.WriteLine($"  {item.Name,-14} {item.Description}");
        }

        return 0;
    }

    private static int Doctor(string[] args)
    {
        var path = ".";
        for (var i = 0; i < args.Length; i++)
        {
            if (Is(args[i], "--path") && i + 1 < args.Length)
            {
                path = args[++i];
            }
        }

        var fullPath = Path.GetFullPath(path);
        var snapshot = ProjectInspector.Inspect(fullPath);
        var diagnostics = DoctorAnalyzer.Analyze(snapshot);

        Console.WriteLine($"🩺 blaze doctor - {fullPath}");

        foreach (var diagnostic in diagnostics)
        {
            var glyph = diagnostic.Level switch
            {
                DiagnosticLevel.Ok => "✓",
                DiagnosticLevel.Warning => "⚠",
                DiagnosticLevel.Error => "✗",
                _ => " ",
            };
            Console.WriteLine($"   {glyph} {diagnostic.Title}");
            if (diagnostic.Hint is not null)
            {
                Console.WriteLine($"       {diagnostic.Hint}");
            }
        }

        var errors = DoctorAnalyzer.CountErrors(diagnostics);
        var warnings = diagnostics.Count(d => d.Level == DiagnosticLevel.Warning);
        Console.WriteLine($"   - {errors} error(s), {warnings} warning(s)");

        return errors > 0 ? 1 : 0;
    }

    private static int Upgrade(string[] args)
    {
        var targetDir = ".";
        string? registryPath = null;
        var apply = false;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--to") && i + 1 < args.Length) { targetDir = args[++i]; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
            else if (Is(a, "--apply")) { apply = true; }
        }

        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        var plan = UpgradePlanner.Plan(source, targetDir);

        if (plan.Count == 0)
        {
            Console.WriteLine("No vendored BlazeUI components found here. Nothing to upgrade.");
            return 0;
        }

        var outdated = plan.Where(e => e.Status == UpgradeStatus.Outdated).ToList();
        var missing = plan.Where(e => e.Status == UpgradeStatus.Missing).ToList();

        Console.WriteLine($"⬆️  blaze upgrade{(apply ? "" : " (dry run - pass --apply to update)")}");

        var manifest = ManifestStore.Load(targetDir);
        var manifestChanged = false;

        foreach (var entry in outdated)
        {
            Console.WriteLine($"   ↑ {entry.Target}  (outdated)");
            if (apply && source.ReadFile(entry.Source) is { } content)
            {
                var destination = SafePath.ResolveWithin(targetDir, entry.Target, entry.Item);
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.WriteAllText(destination, content);
                manifest[ManifestStore.NormalizeTarget(entry.Target)] = ManifestStore.Hash(content);
                manifestChanged = true;
            }
        }

        if (manifestChanged)
        {
            ManifestStore.Save(targetDir, manifest);
        }

        foreach (var entry in missing)
        {
            Console.WriteLine($"   ✗ {entry.Target}  (missing)");
        }

        var upToDate = plan.Count(e => e.Status == UpgradeStatus.UpToDate);
        Console.WriteLine(apply
            ? $"   - updated {outdated.Count}, {upToDate} already current"
            : $"   - {outdated.Count} outdated, {upToDate} up-to-date");

        return 0;
    }

    private static int Remove(string[] args)
    {
        string? name = null;
        var targetDir = ".";
        string? registryPath = null;
        var force = false;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--to") && i + 1 < args.Length) { targetDir = args[++i]; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
            else if (Is(a, "--force")) { force = true; }
            else { name ??= a; }
        }

        if (name is null)
        {
            Console.Error.WriteLine("usage: blaze remove <component> [--to <dir>] [--registry <path|url>] [--force]");
            return 1;
        }

        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        IReadOnlyList<RemoveEntry> plan;
        try
        {
            plan = RemovePlanner.Plan(source, targetDir, name, force);
        }
        catch (KeyNotFoundException)
        {
            Console.Error.WriteLine($"Unknown component '{name}'. Run 'blaze list --components' to see what's available.");
            return 1;
        }

        RemovePlanner.Apply(plan, targetDir);

        Console.WriteLine($"🗑  Removing '{name}'");
        foreach (var entry in plan)
        {
            var (glyph, verdict) = entry.Action switch
            {
                RemoveAction.Remove => ("−", "removed"),
                RemoveAction.KeepShared => ("•", "kept"),
                RemoveAction.KeepModified => ("•", "kept"),
                _ => ("·", "skipped"),
            };
            Console.WriteLine($"   {glyph} {entry.Target}  ({verdict} - {entry.Reason})");
        }

        var removed = plan.Count(e => e.Action == RemoveAction.Remove);
        var kept = plan.Count(e => e.Action is RemoveAction.KeepShared or RemoveAction.KeepModified);
        Console.WriteLine($"   - removed {removed}, kept {kept}");

        return 0;
    }

    private static int Diff(string[] args)
    {
        string? name = null;
        var targetDir = ".";
        string? registryPath = null;

        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (Is(a, "--to") && i + 1 < args.Length) { targetDir = args[++i]; }
            else if (Is(a, "--registry") && i + 1 < args.Length) { registryPath = args[++i]; }
            else { name ??= a; }
        }

        var source = OpenRegistry(registryPath);
        if (source is null)
        {
            return 1;
        }

        IReadOnlyList<DiffEntry> entries;
        try
        {
            entries = DiffPlanner.Plan(source, targetDir, name);
        }
        catch (KeyNotFoundException)
        {
            Console.Error.WriteLine($"Unknown component '{name}'. Run 'blaze list --components' to see what's available.");
            return 1;
        }

        if (entries.Count == 0)
        {
            Console.WriteLine("No vendored BlazeUI components found here. Nothing to diff.");
            return 0;
        }

        Console.WriteLine($"🔍 blaze diff{(name is null ? string.Empty : $" '{name}'")}");

        foreach (var group in entries.GroupBy(e => e.Item, StringComparer.OrdinalIgnoreCase))
        {
            Console.WriteLine($"   {group.Key}");
            foreach (var entry in group)
            {
                var (glyph, label) = entry.Status switch
                {
                    DiffStatus.UpToDate => ("✓", "up to date"),
                    DiffStatus.Modified => ("±", "modified locally"),
                    DiffStatus.Outdated => ("↑", "outdated"),
                    _ => ("✗", "missing"),
                };
                var delta = entry.Status == DiffStatus.UpToDate
                    ? string.Empty
                    : $", +{entry.AddedLines}/-{entry.RemovedLines}";
                Console.WriteLine($"     {glyph} {entry.Target}  ({label}{delta})");
            }
        }

        var upToDate = entries.Count(e => e.Status == DiffStatus.UpToDate);
        var modified = entries.Count(e => e.Status == DiffStatus.Modified);
        var outdatedCount = entries.Count(e => e.Status == DiffStatus.Outdated);
        var missingCount = entries.Count(e => e.Status == DiffStatus.Missing);
        Console.WriteLine($"   - {upToDate} up-to-date, {modified} modified locally, {outdatedCount} outdated, {missingCount} missing");

        return 0;
    }

    private static int Unknown(string verb)
    {
        Console.Error.WriteLine($"Unknown command: '{verb}'. Run 'blaze --help'.");
        return 1;
    }

    private static int Ok(Action action)
    {
        action();
        return 0;
    }

    private static void PrintHelp()
    {
        Console.WriteLine(
            """
            ⚡ BlazeUI CLI - the developer's primary interface

            Usage:
              blaze <command> [options]

            Commands:
              new <Name> [options]    Scaffold a new BlazeUI app (vendors components)
                  --to <dir>          Target directory (default: ./<Name>)
                  --registry <ref>    Path or URL to registry.json
                  --force             Scaffold into a non-empty directory
              add <name> [options]    Copy a component (and its deps) into your project
                  --to <dir>          Target project directory (default: .)
                  --registry <ref>    Path or URL to registry.json
                  --force             Overwrite existing files
                  --dry-run           Show what would happen without writing
              remove <name>           Delete a vendored component's files
                  --to <dir>          Target project directory (default: .)
                  --registry <ref>    Path or URL to registry.json
                  --force             Also delete locally modified files
              diff [name]             Show vendored files vs the registry (+N/-M lines)
                  --to <dir>          Target project directory (default: .)
                  --registry <ref>    Path or URL to registry.json
              list [--components]     List packages, or installable components
                  --registry <ref>    Path or URL to registry.json
              meta [--out <file>]     Emit machine-readable component metadata (JSON)
              doctor [--path <dir>]   Diagnose a project's BlazeUI setup
              upgrade [--apply]       Re-sync vendored components to the registry
              version                 Print the CLI version
              help                    Show this help

            The registry resolves in order: --registry (path or http(s) URL),
            the BLAZE_REGISTRY environment variable, a registry/registry.json
            found by searching upward from the current directory, and finally
            the registry embedded in the tool itself.

            Learn more: https://github.com/blazeui/blazeui
            """);
    }
}
