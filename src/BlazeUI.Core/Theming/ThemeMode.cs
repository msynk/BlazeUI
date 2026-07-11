namespace BlazeUI.Core.Theming;

/// <summary>
/// The set of built-in BlazeUI color schemes. Custom themes are layered on top
/// via the <c>BlazeUI.Themes</c> token engine.
/// </summary>
public enum ThemeMode
{
    /// <summary>Follow the operating system / browser preference.</summary>
    System,

    /// <summary>Light color scheme.</summary>
    Light,

    /// <summary>Dark color scheme.</summary>
    Dark,

    /// <summary>Pure-black dark scheme optimized for OLED/AMOLED displays.</summary>
    Amoled,

    /// <summary>High-contrast scheme for accessibility (WCAG AAA contrast).</summary>
    HighContrast,
}
