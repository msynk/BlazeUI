namespace BlazeUI.Mcp;

/// <summary>A concise component/block listing entry.</summary>
public sealed record ComponentSummary
{
    /// <summary>The catalog component name (e.g. "Button").</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The human-readable title (registry title, or the name).</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>The grouping category (e.g. "Actions", "Forms").</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>A one-line description.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>The registry item type ("component", "block", "style"), when known.</summary>
    public string? Type { get; init; }
}

/// <summary>A single component parameter, projected for MCP consumers.</summary>
public sealed record ParameterInfo
{
    public string Name { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public string? Default { get; init; }

    public string? Description { get; init; }

    public bool Required { get; init; }
}

/// <summary>A registry file mapping (registry source path -> project target path).</summary>
public sealed record FileInfoEntry
{
    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;
}

/// <summary>Full metadata for one component.</summary>
public sealed record ComponentDetail
{
    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string? Example { get; init; }

    public string? RegistryName { get; init; }

    public string? Type { get; init; }

    public IReadOnlyList<string> RegistryDependencies { get; init; } = [];

    public IReadOnlyList<ParameterInfo> Parameters { get; init; } = [];

    public IReadOnlyList<FileInfoEntry> Files { get; init; } = [];
}

/// <summary>The actual source content of one registry file.</summary>
public sealed record SourceFile
{
    public string Target { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string? Content { get; init; }

    /// <summary>True when the registry source path could not be read.</summary>
    public bool Missing { get; init; }
}

/// <summary>The source code of every file a component vendors.</summary>
public sealed record ComponentSourceResult
{
    public string Name { get; init; } = string.Empty;

    public string RegistryName { get; init; } = string.Empty;

    public string Origin { get; init; } = string.Empty;

    public IReadOnlyList<SourceFile> Files { get; init; } = [];
}

/// <summary>Usage examples for one component.</summary>
public sealed record ExamplesResult
{
    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<string> Examples { get; init; } = [];
}

/// <summary>One file entry within an install plan.</summary>
public sealed record InstallPlanFile
{
    public string Target { get; init; } = string.Empty;

    /// <summary>Copied / Overwritten / Skipped / Updated / MissingSource.</summary>
    public string Status { get; init; } = string.Empty;
}

/// <summary>The result of an <c>add_component</c> call (dry run or real).</summary>
public sealed record InstallPlanResult
{
    public string Name { get; init; } = string.Empty;

    public string TargetDirectory { get; init; } = string.Empty;

    public bool DryRun { get; init; }

    public bool Rejected { get; init; }

    public string? Message { get; init; }

    /// <summary>Dependency-first install order (registry item names).</summary>
    public IReadOnlyList<string> InstallOrder { get; init; } = [];

    public IReadOnlyList<InstallPlanFile> Files { get; init; } = [];

    public int WouldWrite { get; init; }

    public int Skipped { get; init; }

    public int Missing { get; init; }
}

/// <summary>A single design token.</summary>
public sealed record ThemeToken
{
    public string Name { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string Purpose { get; init; } = string.Empty;
}

/// <summary>The design-token surface and the theme modes BlazeUI ships.</summary>
public sealed record ThemeTokensResult
{
    public string Source { get; init; } = string.Empty;

    public IReadOnlyList<string> Modes { get; init; } = [];

    public IReadOnlyList<ThemeToken> Tokens { get; init; } = [];
}

/// <summary>Accessibility / keyboard guidance for one component.</summary>
public sealed record AccessibilityResult
{
    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public IReadOnlyList<string> Notes { get; init; } = [];
}

/// <summary>A simple error envelope returned when a tool cannot fulfil a request.</summary>
public sealed record ToolError
{
    public string Error { get; init; } = string.Empty;
}
