using BlazeUI.Cli.Doctor;
using BlazeUI.Cli.Registry;
using BlazeUI.Cli.Scaffolding;

namespace BlazeUI.Cli;

/// <summary>
/// Dispatches the top-level <c>blaze</c> verbs. Each verb is a small, testable unit.
/// </summary>
internal static class CommandRouter
{
    private const string Version = "0.1.0-dev";

    public static int Run(string[] args)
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
        if (Is(verb, "list")) return rest.Any(a => Is(a, "--components")) ? ListComponents() : List();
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
            Console.Error.WriteLine("usage: blaze new <Name> [--to <dir>] [--registry <path>] [--force]");
            return 1;
        }

        targetDir ??= name;

        // The starter vendors component source, so a registry is required.
        var registryFile = registryPath ?? RegistryLoader.Find(Directory.GetCurrentDirectory());
        if (registryFile is null || !File.Exists(registryFile))
        {
            Console.Error.WriteLine("Could not locate a BlazeUI registry. Pass --registry <path to registry.json>.");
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
        var registry = RegistryLoader.Load(registryFile);
        var sourceRoot = RegistryLoader.SourceRootFor(registryFile);
        var plan = ResolveMany(registry, StarterComponents);
        var outcomes = ComponentInstaller.Install(plan, sourceRoot, targetDir, force: true);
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
            Console.Error.WriteLine("usage: blaze add <component> [--to <dir>] [--registry <path>] [--force] [--dry-run]");
            return 1;
        }

        var registryFile = registryPath ?? RegistryLoader.Find(Directory.GetCurrentDirectory());
        if (registryFile is null || !File.Exists(registryFile))
        {
            Console.Error.WriteLine("Could not locate a BlazeUI registry. Pass --registry <path to registry.json>.");
            return 1;
        }

        IReadOnlyList<RegistryItem> plan;
        try
        {
            var registry = RegistryLoader.Load(registryFile);
            plan = DependencyResolver.Resolve(registry, name);
        }
        catch (KeyNotFoundException)
        {
            Console.Error.WriteLine($"Unknown component '{name}'. Run 'blaze list --components' to see what's available.");
            return 1;
        }
        catch (Exception ex) when (ex is FormatException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Registry error: {ex.Message}");
            return 1;
        }

        var sourceRoot = RegistryLoader.SourceRootFor(registryFile);
        var deps = plan.Where(i => !string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();

        Console.WriteLine($"⚡ Adding '{name}'{(dryRun ? " (dry run)" : string.Empty)} - you own this code.");
        if (deps.Count > 0)
        {
            Console.WriteLine($"   includes dependencies: {string.Join(", ", deps.Select(d => d.Name))}");
        }

        var outcomes = ComponentInstaller.Install(plan, sourceRoot, targetDir, force, dryRun);

        foreach (var outcome in outcomes)
        {
            var glyph = outcome.Status switch
            {
                InstallStatus.Copied => "＋",
                InstallStatus.Overwritten => "↻",
                InstallStatus.Skipped => "•",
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

    private static int List()
    {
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

    private static int ListComponents()
    {
        var registryFile = RegistryLoader.Find(Directory.GetCurrentDirectory());
        if (registryFile is null)
        {
            Console.Error.WriteLine("No registry found in this directory tree. Pass --registry or run inside a BlazeUI repo.");
            return 1;
        }

        var registry = RegistryLoader.Load(registryFile);
        Console.WriteLine("Installable components (blaze add <name>):");
        foreach (var item in registry.Items)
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

        var registryFile = registryPath ?? RegistryLoader.Find(Directory.GetCurrentDirectory());
        if (registryFile is null || !File.Exists(registryFile))
        {
            Console.Error.WriteLine("Could not locate a BlazeUI registry. Pass --registry <path to registry.json>.");
            return 1;
        }

        var registry = RegistryLoader.Load(registryFile);
        var sourceRoot = RegistryLoader.SourceRootFor(registryFile);
        var plan = UpgradePlanner.Plan(registry, sourceRoot, targetDir);

        if (plan.Count == 0)
        {
            Console.WriteLine("No vendored BlazeUI components found here. Nothing to upgrade.");
            return 0;
        }

        var outdated = plan.Where(e => e.Status == UpgradeStatus.Outdated).ToList();
        var missing = plan.Where(e => e.Status == UpgradeStatus.Missing).ToList();

        Console.WriteLine($"⬆️  blaze upgrade{(apply ? "" : " (dry run - pass --apply to update)")}");

        foreach (var entry in outdated)
        {
            Console.WriteLine($"   ↑ {entry.Target}  (outdated)");
            if (apply)
            {
                var source = Path.GetFullPath(Path.Combine(sourceRoot, entry.Source));
                var destination = Path.GetFullPath(Path.Combine(targetDir, entry.Target));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                File.Copy(source, destination, overwrite: true);
            }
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
                  --registry <path>   Path to registry.json (default: search upward)
                  --force             Scaffold into a non-empty directory
              add <name> [options]    Copy a component (and its deps) into your project
                  --to <dir>          Target project directory (default: .)
                  --registry <path>   Path to registry.json (default: search upward)
                  --force             Overwrite existing files
                  --dry-run           Show what would happen without writing
              list [--components]     List packages, or installable components
              meta [--out <file>]     Emit machine-readable component metadata (JSON)
              doctor [--path <dir>]   Diagnose a project's BlazeUI setup
              upgrade [--apply]       Re-sync vendored components to the registry
              version                 Print the CLI version
              help                    Show this help

            Learn more: https://github.com/blazeui/blazeui
            """);
    }
}
