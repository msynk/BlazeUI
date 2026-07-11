namespace BlazeUI.CodeGen;

/// <summary>Machine-readable description of a single component parameter.</summary>
public sealed record ComponentParameter
{
    /// <summary>The parameter name (e.g. "Variant").</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The C# type (e.g. "ButtonVariant", "bool", "string?").</summary>
    public string Type { get; init; } = string.Empty;

    /// <summary>The default value expression, if any.</summary>
    public string? Default { get; init; }

    /// <summary>A short description of what the parameter does.</summary>
    public string? Description { get; init; }

    /// <summary>Whether the parameter must be supplied.</summary>
    public bool Required { get; init; }
}

/// <summary>Machine-readable description of a BlazeUI component.</summary>
public sealed record ComponentMetadata
{
    /// <summary>The component name (e.g. "Button").</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>A grouping category (e.g. "Actions", "Forms", "Overlay").</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>A one-line description.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>The component's parameters.</summary>
    public IReadOnlyList<ComponentParameter> Parameters { get; init; } = [];

    /// <summary>A minimal usage example.</summary>
    public string? Example { get; init; }
}

/// <summary>The root catalog document - the artifact tooling and LLMs consume.</summary>
public sealed record ComponentCatalogDocument
{
    /// <summary>The catalog schema/content version.</summary>
    public string Version { get; init; } = string.Empty;

    /// <summary>All documented components.</summary>
    public IReadOnlyList<ComponentMetadata> Components { get; init; } = [];
}
