using BlazeUI.Cli.Registry;
using Xunit;

namespace BlazeUI.Cli.Tests;

public sealed class DependencyResolverTests
{
    private static ComponentRegistry BuildRegistry(params (string Name, string[] Deps)[] items) => new()
    {
        Version = "test",
        Items = items.Select(i => new RegistryItem
        {
            Name = i.Name,
            RegistryDependencies = i.Deps,
        }).ToList(),
    };

    [Fact]
    public void Resolve_OrdersDependenciesFirst()
    {
        var registry = BuildRegistry(
            ("spinner", []),
            ("button", ["spinner"]));

        var order = DependencyResolver.Resolve(registry, "button").Select(i => i.Name).ToArray();

        Assert.Equal(new[] { "spinner", "button" }, order);
    }

    [Fact]
    public void Resolve_DeduplicatesSharedDependencies()
    {
        var registry = BuildRegistry(
            ("base", []),
            ("a", ["base"]),
            ("b", ["base"]),
            ("combo", ["a", "b"]));

        var order = DependencyResolver.Resolve(registry, "combo").Select(i => i.Name).ToArray();

        Assert.Equal(new[] { "base", "a", "b", "combo" }, order);
    }

    [Fact]
    public void Resolve_UnknownItem_Throws()
    {
        var registry = BuildRegistry(("button", []));

        Assert.Throws<KeyNotFoundException>(() => DependencyResolver.Resolve(registry, "missing"));
    }

    [Fact]
    public void Resolve_Cycle_Throws()
    {
        var registry = BuildRegistry(
            ("a", ["b"]),
            ("b", ["a"]));

        Assert.Throws<InvalidOperationException>(() => DependencyResolver.Resolve(registry, "a"));
    }
}
