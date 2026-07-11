namespace BlazeUI.Cli.Doctor;

/// <summary>The severity of a <see cref="Diagnostic"/>.</summary>
public enum DiagnosticLevel
{
    /// <summary>All good.</summary>
    Ok,

    /// <summary>Something is suboptimal but not broken.</summary>
    Warning,

    /// <summary>Something is wrong and needs fixing.</summary>
    Error,
}

/// <summary>A single finding produced by <c>blaze doctor</c>.</summary>
/// <param name="Level">The severity.</param>
/// <param name="Title">A short summary line.</param>
/// <param name="Hint">Optional guidance on how to resolve or what it means.</param>
public sealed record Diagnostic(DiagnosticLevel Level, string Title, string? Hint = null);
