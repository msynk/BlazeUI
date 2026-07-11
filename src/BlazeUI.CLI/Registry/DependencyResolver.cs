namespace BlazeUI.Cli.Registry;

/// <summary>
/// Resolves a registry item and its transitive <c>registryDependencies</c> into a
/// deduplicated, dependency-first install order.
/// </summary>
public static class DependencyResolver
{
    /// <summary>
    /// Returns <paramref name="name"/> and all of its dependencies, with each
    /// dependency ordered before the item that requires it.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The item or one of its dependencies is missing.</exception>
    /// <exception cref="InvalidOperationException">A dependency cycle is detected.</exception>
    public static IReadOnlyList<RegistryItem> Resolve(ComponentRegistry registry, string name)
    {
        ArgumentNullException.ThrowIfNull(registry);

        var byName = new Dictionary<string, RegistryItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in registry.Items)
        {
            byName[item.Name] = item;
        }

        var ordered = new List<RegistryItem>();
        var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        Visit(name);
        return ordered;

        void Visit(string current)
        {
            if (completed.Contains(current))
            {
                return;
            }

            if (!byName.TryGetValue(current, out var item))
            {
                throw new KeyNotFoundException($"Registry item '{current}' was not found.");
            }

            if (!visiting.Add(current))
            {
                throw new InvalidOperationException($"Cyclic registry dependency detected at '{current}'.");
            }

            foreach (var dependency in item.RegistryDependencies)
            {
                Visit(dependency);
            }

            visiting.Remove(current);
            completed.Add(current);
            ordered.Add(item);
        }
    }
}
