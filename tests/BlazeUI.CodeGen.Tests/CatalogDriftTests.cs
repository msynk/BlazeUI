using System.Reflection;
using BlazeUI.CodeGen;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.CodeGen.Tests;

/// <summary>
/// Guards the hand-written <see cref="ComponentCatalog"/> against silently
/// drifting from the real component types: every entry must name a real
/// component, every listed parameter must exist, every public component in the
/// UI assemblies (Components, Charts, DataGrid) must be documented, and every
/// public <c>[Parameter]</c> on a documented component must appear in its
/// catalog entry.
/// </summary>
public sealed class CatalogDriftTests
{
    // The catalog documents components from these assemblies.
    private static readonly Assembly ComponentsAssembly = typeof(BlazeUI.Components.Button).Assembly;
    private static readonly Assembly ChartsAssembly = typeof(BlazeUI.Charts.BarChart).Assembly;
    private static readonly Assembly DataGridAssembly = typeof(BlazeUI.DataGrid.DataGrid<>).Assembly;

    // Public component types that are rendering infrastructure rather than
    // user-facing API, so they intentionally have no catalog entry.
    // - SvgText: Razor helper for SVG <text> (Razor reserves the tag in
    //   markup); charts compose it, apps are not expected to.
    private static readonly HashSet<string> InfrastructureComponents = new(StringComparer.Ordinal)
    {
        "SvgText",
    };

    // Parameters that are intentionally undocumented on every component:
    // - Class: a styling pass-through present on most components; documenting
    //   it on each entry would only add noise for code generation.
    private static readonly HashSet<string> UndocumentedParameters = new(StringComparer.Ordinal)
    {
        "Class",
    };

    /// <summary>Generic components are matched by name without arity ("RadioGroup`1" -> "RadioGroup").</summary>
    private static string BareName(Type type)
    {
        var name = type.Name;
        var backtick = name.IndexOf('`', StringComparison.Ordinal);
        return backtick >= 0 ? name[..backtick] : name;
    }

    private static Dictionary<string, Type> PublicComponents(params Assembly[] assemblies)
        => assemblies
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => !t.IsAbstract && typeof(ComponentBase).IsAssignableFrom(t))
            .ToDictionary(BareName, t => t, StringComparer.Ordinal);

    private static Dictionary<string, Type> AllPublicComponents()
        => PublicComponents(ComponentsAssembly, ChartsAssembly, DataGridAssembly);

    private static List<PropertyInfo> ParameterProperties(Type componentType)
        => [.. componentType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<ParameterAttribute>() is not null)];

    private static HashSet<string> ParameterNames(Type componentType)
        => ParameterProperties(componentType)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

    [Fact]
    public void EveryCatalogEntry_NamesARealComponentType()
    {
        var real = AllPublicComponents();

        var unknown = ComponentCatalog.Components
            .Where(c => !real.ContainsKey(c.Name))
            .Select(c => c.Name)
            .ToList();

        Assert.True(
            unknown.Count == 0,
            $"Catalog entries with no matching component type: {string.Join(", ", unknown)}. "
            + "Remove them from ComponentCatalog or rename them to match the real type.");
    }

    [Fact]
    public void EveryCatalogParameter_ExistsOnItsComponent()
    {
        var real = AllPublicComponents();
        var mismatches = new List<string>();

        foreach (var entry in ComponentCatalog.Components)
        {
            if (!real.TryGetValue(entry.Name, out var type))
            {
                continue; // reported by EveryCatalogEntry_NamesARealComponentType
            }

            var actual = ParameterNames(type);
            mismatches.AddRange(entry.Parameters
                .Where(p => !actual.Contains(p.Name))
                .Select(p => $"{entry.Name}.{p.Name}"));
        }

        Assert.True(
            mismatches.Count == 0,
            $"Catalog parameters that do not exist as [Parameter] properties: {string.Join(", ", mismatches)}. "
            + "Fix the names in ComponentCatalog to match the component's parameters.");
    }

    [Fact]
    public void EveryPublicComponent_HasACatalogEntry()
    {
        var documented = ComponentCatalog.Components
            .Select(c => c.Name)
            .ToHashSet(StringComparer.Ordinal);

        var missing = AllPublicComponents().Keys
            .Where(name => !documented.Contains(name) && !InfrastructureComponents.Contains(name))
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.True(
            missing.Count == 0,
            $"Public components missing from ComponentCatalog: {string.Join(", ", missing)}. "
            + "Add an entry for each to src/BlazeUI.CodeGen/ComponentCatalog.cs.");
    }

    [Fact]
    public void EveryComponentParameter_AppearsInItsCatalogEntry()
    {
        var real = AllPublicComponents();
        var missing = new List<string>();

        foreach (var entry in ComponentCatalog.Components)
        {
            if (!real.TryGetValue(entry.Name, out var type))
            {
                continue; // reported by EveryCatalogEntry_NamesARealComponentType
            }

            var documented = entry.Parameters
                .Select(p => p.Name)
                .ToHashSet(StringComparer.Ordinal);
            var allNames = ParameterNames(type);

            foreach (var property in ParameterProperties(type))
            {
                var name = property.Name;
                if (documented.Contains(name) || UndocumentedParameters.Contains(name))
                {
                    continue;
                }

                // The catch-all splat (CaptureUnmatchedValues) is plumbing, not API.
                if (property.GetCustomAttribute<ParameterAttribute>()!.CaptureUnmatchedValues)
                {
                    continue;
                }

                // "XChanged" companions of a documented "X" are implied by the
                // @bind-X guidance in the entry and stay undocumented.
                if (name.EndsWith("Changed", StringComparison.Ordinal)
                    && allNames.Contains(name[..^"Changed".Length]))
                {
                    continue;
                }

                missing.Add($"{entry.Name}.{name}");
            }
        }

        Assert.True(
            missing.Count == 0,
            $"[Parameter] properties missing from their ComponentCatalog entry: {string.Join(", ", missing)}. "
            + "Document them in src/BlazeUI.CodeGen/ComponentCatalog.cs (or extend the intentional allowlist).");
    }
}
