using System.ComponentModel;
using System.Text.Json;
using BlazeUI.Cli.Registry;
using BlazeUI.CodeGen;
using ModelContextProtocol.Server;

namespace BlazeUI.Mcp;

/// <summary>
/// The BlazeUI MCP tool surface: a thin layer over the CodeGen
/// <see cref="ComponentCatalog"/> (machine-readable metadata) and the CLI
/// registry engine (<see cref="IRegistrySource"/>, <see cref="DependencyResolver"/>,
/// <see cref="ComponentInstaller"/> and the path-traversal-safe <see cref="SafePath"/>).
/// It duplicates none of that logic; every method returns a JSON string.
/// </summary>
[McpServerToolType]
public sealed class BlazeUiTools
{
    private readonly IRegistrySource _source;

    // Registry item lookup keyed by both name ("button") and title ("Button").
    private readonly Dictionary<string, RegistryItem> _byKey;

    /// <summary>Creates the tool set over a resolved registry source.</summary>
    public BlazeUiTools(IRegistrySource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;

        _byKey = new Dictionary<string, RegistryItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in source.Registry.Items)
        {
            _byKey.TryAdd(item.Name, item);
            _byKey.TryAdd(item.Title, item);
        }
    }

    [McpServerTool(Name = "list_components")]
    [Description("List every BlazeUI component in the catalog (name, title, category, description). Optionally filter to a single category.")]
    public string ListComponents(
        [Description("Optional category filter, e.g. \"Forms\", \"Actions\", \"Overlay\". Case-insensitive. Omit for all components.")]
        string? category = null)
    {
        var query = ComponentCatalog.Components.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(c => string.Equals(c.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        var list = query.Select(ToSummary).ToList();
        return Serialize(list);
    }

    [McpServerTool(Name = "search_components")]
    [Description("Search the BlazeUI catalog by keyword. Matches component names, descriptions and parameter names/types/descriptions (case-insensitive substring).")]
    public string SearchComponents(
        [Description("The search text, e.g. \"date\", \"chart\", \"accessible dropdown\".")]
        string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Serialize(new List<ComponentSummary>());
        }

        var terms = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var matches = ComponentCatalog.Components
            .Where(c => terms.All(t => Matches(c, t)))
            .Select(ToSummary)
            .ToList();
        return Serialize(matches);
    }

    [McpServerTool(Name = "get_component")]
    [Description("Get the full metadata for one component: description, every parameter (name/type/default/description/required), a usage example, its category and the registry file list (source and target paths).")]
    public string GetComponent(
        [Description("The component name, e.g. \"Button\" (case-insensitive).")]
        string name)
    {
        var meta = ComponentCatalog.Find(name);
        var item = FindItem(name);
        if (meta is null && item is null)
        {
            return NotFound(name);
        }

        var files = item?.Files.Select(f => new FileInfoEntry { Source = f.Source, Target = f.Target }).ToList()
                    ?? [];

        var detail = new ComponentDetail
        {
            Name = meta?.Name ?? item!.Title,
            Category = meta?.Category ?? RegistryTypeToCategory(item!.Type),
            Description = meta?.Description ?? item!.Description,
            Example = meta?.Example,
            RegistryName = item?.Name,
            Type = item?.Type,
            RegistryDependencies = item?.RegistryDependencies ?? [],
            Parameters = meta?.Parameters.Select(ToParameter).ToList() ?? [],
            Files = files,
        };

        return JsonSerializer.Serialize(detail, McpJsonContext.Default.ComponentDetail);
    }

    [McpServerTool(Name = "get_component_source")]
    [Description("Return the actual source code of every file a component vendors, read through the CLI registry source (filesystem or embedded). Lets the AI see the real BlazeUI implementation.")]
    public string GetComponentSource(
        [Description("The component name, e.g. \"Button\" (case-insensitive).")]
        string name)
    {
        var item = FindItem(name);
        if (item is null)
        {
            return NotFound(name);
        }

        var files = item.Files.Select(f =>
        {
            var content = _source.ReadFile(f.Source);
            return new SourceFile
            {
                Target = f.Target,
                Source = f.Source,
                Content = content,
                Missing = content is null,
            };
        }).ToList();

        var result = new ComponentSourceResult
        {
            Name = item.Title,
            RegistryName = item.Name,
            Origin = _source.Origin,
            Files = files,
        };

        return JsonSerializer.Serialize(result, McpJsonContext.Default.ComponentSourceResult);
    }

    [McpServerTool(Name = "get_examples")]
    [Description("Return the usage example(s) for one component from the catalog.")]
    public static string GetExamples(
        [Description("The component name, e.g. \"Dialog\" (case-insensitive).")]
        string name)
    {
        var meta = ComponentCatalog.Find(name);
        if (meta is null)
        {
            return NotFound(name);
        }

        var examples = string.IsNullOrWhiteSpace(meta.Example) ? new List<string>() : [meta.Example];
        var result = new ExamplesResult { Name = meta.Name, Examples = examples };
        return JsonSerializer.Serialize(result, McpJsonContext.Default.ExamplesResult);
    }

    [McpServerTool(Name = "add_component")]
    [Description("Resolve a component's dependency graph and report the install plan (which files would be written where). dryRun defaults to TRUE for safety: pass dryRun=false to actually write files. Every target is validated with SafePath so nothing is ever written outside targetDirectory.")]
    public string AddComponent(
        [Description("The component or block name to install, e.g. \"Button\" (case-insensitive).")]
        string name,
        [Description("The consumer project directory that files are written into (the install root). Registry-supplied targets are resolved within it and cannot escape it.")]
        string targetDirectory,
        [Description("When true (the default) nothing is written - only the plan is returned. Pass false to actually copy the files.")]
        bool dryRun = true)
    {
        if (string.IsNullOrWhiteSpace(targetDirectory))
        {
            return Error("targetDirectory is required.");
        }

        var item = FindItem(name);
        if (item is null)
        {
            return NotFound(name);
        }

        IReadOnlyList<RegistryItem> plan;
        try
        {
            plan = DependencyResolver.Resolve(_source.Registry, item.Name);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
        {
            return Error(ex.Message);
        }

        IReadOnlyList<InstallOutcome> outcomes;
        try
        {
            // ComponentInstaller validates every target through SafePath up front,
            // so an unsafe (path-traversal) target aborts before anything is written.
            outcomes = ComponentInstaller.Install(plan, _source, targetDirectory, force: false, dryRun: dryRun);
        }
        catch (UnsafeRegistryPathException ex)
        {
            var rejected = new InstallPlanResult
            {
                Name = item.Name,
                TargetDirectory = targetDirectory,
                DryRun = dryRun,
                Rejected = true,
                Message = ex.Message,
                InstallOrder = plan.Select(p => p.Name).ToList(),
            };
            return JsonSerializer.Serialize(rejected, McpJsonContext.Default.InstallPlanResult);
        }

        var files = outcomes
            .Select(o => new InstallPlanFile { Target = o.Target, Status = o.Status.ToString() })
            .ToList();

        var result = new InstallPlanResult
        {
            Name = item.Name,
            TargetDirectory = Path.GetFullPath(targetDirectory),
            DryRun = dryRun,
            Rejected = false,
            Message = dryRun
                ? "Dry run: no files were written. Re-run with dryRun=false to install."
                : "Files installed.",
            InstallOrder = plan.Select(p => p.Name).ToList(),
            Files = files,
            WouldWrite = outcomes.Count(o => o.Status is InstallStatus.Copied or InstallStatus.Overwritten),
            Skipped = outcomes.Count(o => o.Status == InstallStatus.Skipped),
            Missing = outcomes.Count(o => o.Status == InstallStatus.MissingSource),
        };

        return JsonSerializer.Serialize(result, McpJsonContext.Default.InstallPlanResult);
    }

    [McpServerTool(Name = "get_theme_tokens")]
    [Description("Return the BlazeUI design tokens (CSS custom properties) - token name, light-theme value and purpose - plus the theme modes (light, dark, amoled, high-contrast, system).")]
    public string GetThemeTokens()
    {
        var css = _source.ReadFile(ThemeTokens.SourcePath);
        if (css is null)
        {
            return Error($"Could not read the theme tokens at '{ThemeTokens.SourcePath}' from {_source.Origin}.");
        }

        var result = new ThemeTokensResult
        {
            Source = ThemeTokens.SourcePath,
            Modes = ThemeTokens.Modes,
            Tokens = ThemeTokens.Parse(css),
        };

        return JsonSerializer.Serialize(result, McpJsonContext.Default.ThemeTokensResult);
    }

    [McpServerTool(Name = "list_blocks")]
    [Description("List the block-type registry items (composite building blocks such as StatCard and PageHeader), distinguished from plain components by their registry type.")]
    public string ListBlocks()
    {
        var blocks = _source.Registry.Items
            .Where(i => string.Equals(i.Type, "block", StringComparison.OrdinalIgnoreCase))
            .Select(i => new ComponentSummary
            {
                Name = i.Title,
                Title = i.Title,
                Category = "Blocks",
                Description = i.Description,
                Type = i.Type,
            })
            .ToList();

        return Serialize(blocks);
    }

    [McpServerTool(Name = "get_accessibility_notes")]
    [Description("Return accessibility and keyboard-interaction guidance for one component (derived from its WAI-ARIA description plus a curated keyboard note for its role).")]
    public static string GetAccessibilityNotes(
        [Description("The component name, e.g. \"Dialog\" (case-insensitive).")]
        string name)
    {
        var meta = ComponentCatalog.Find(name);
        if (meta is null)
        {
            return NotFound(name);
        }

        var result = new AccessibilityResult
        {
            Name = meta.Name,
            Category = meta.Category,
            Notes = AccessibilityNotes.For(meta),
        };

        return JsonSerializer.Serialize(result, McpJsonContext.Default.AccessibilityResult);
    }

    // ---- helpers -------------------------------------------------------------

    private RegistryItem? FindItem(string name)
        => !string.IsNullOrWhiteSpace(name) && _byKey.TryGetValue(name.Trim(), out var item) ? item : null;

    private ComponentSummary ToSummary(ComponentMetadata c)
    {
        _byKey.TryGetValue(c.Name, out var item);
        return new ComponentSummary
        {
            Name = c.Name,
            Title = item?.Title ?? c.Name,
            Category = c.Category,
            Description = c.Description,
            Type = item?.Type,
        };
    }

    private static ParameterInfo ToParameter(ComponentParameter p) => new()
    {
        Name = p.Name,
        Type = p.Type,
        Default = p.Default,
        Description = p.Description,
        Required = p.Required,
    };

    private static bool Matches(ComponentMetadata c, string term)
    {
        if (c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
            || c.Category.Contains(term, StringComparison.OrdinalIgnoreCase)
            || c.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var p in c.Parameters)
        {
            if (p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || p.Type.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (p.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                return true;
            }
        }

        return false;
    }

    private static string RegistryTypeToCategory(string type) => type switch
    {
        "block" => "Blocks",
        "style" => "Theming",
        _ => "Components",
    };

    private static string Serialize(IReadOnlyList<ComponentSummary> list)
        => JsonSerializer.Serialize(list, McpJsonContext.Default.IReadOnlyListComponentSummary);

    private static string NotFound(string name)
        => Error($"No BlazeUI component named '{name}' was found. Use list_components or search_components to discover valid names.");

    private static string Error(string message)
        => JsonSerializer.Serialize(new ToolError { Error = message }, McpJsonContext.Default.ToolError);
}
