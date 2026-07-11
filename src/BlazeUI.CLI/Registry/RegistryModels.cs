namespace BlazeUI.Cli.Registry;

/// <summary>The BlazeUI component registry - the index that drives <c>blaze add</c>.</summary>
public sealed record ComponentRegistry
{
    public string Version { get; init; } = string.Empty;

    public IReadOnlyList<RegistryItem> Items { get; init; } = [];
}

/// <summary>A single installable registry item (component, block, etc.).</summary>
public sealed record RegistryItem
{
    public string Name { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Type { get; init; } = "component";

    /// <summary>Other registry items this item requires (installed first).</summary>
    public IReadOnlyList<string> RegistryDependencies { get; init; } = [];

    /// <summary>The source files copied into the consumer's project.</summary>
    public IReadOnlyList<RegistryFile> Files { get; init; } = [];
}

/// <summary>A file to copy: <see cref="Source"/> (in the registry) to <see cref="Target"/> (in the project).</summary>
public sealed record RegistryFile
{
    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;
}
