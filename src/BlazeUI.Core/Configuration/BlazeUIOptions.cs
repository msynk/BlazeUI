namespace BlazeUI.Core.Configuration;

/// <summary>
/// Root configuration for the BlazeUI ecosystem. Every BlazeUI package reads
/// from this single options object so the platform stays cohesive.
/// </summary>
public sealed class BlazeUIOptions
{
    /// <summary>
    /// The theme applied when the application starts. Defaults to
    /// <see cref="Theming.ThemeMode.System"/> so BlazeUI follows the OS preference.
    /// </summary>
    public Theming.ThemeMode DefaultTheme { get; set; } = Theming.ThemeMode.System;

    /// <summary>
    /// When <see langword="true"/> BlazeUI emits development-time diagnostics
    /// (consumed by <c>BlazeUI.DevTools</c>). Should be disabled in production.
    /// </summary>
    public bool EnableDiagnostics { get; set; }
}
