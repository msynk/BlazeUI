namespace BlazeUI.Core.Theming;

/// <summary>
/// Coordinates the active <see cref="ThemeMode"/> across a BlazeUI application.
/// Registered as a scoped service by <c>AddBlazeUICore</c>.
/// </summary>
public interface IThemeService
{
    /// <summary>The currently active theme, as chosen by the app/user (may be <see cref="ThemeMode.System"/>).</summary>
    ThemeMode Current { get; }

    /// <summary>
    /// The theme that is effectively applied. Unlike <see cref="Current"/> this is
    /// never <see cref="ThemeMode.System"/>: once the OS preference has been
    /// detected (by <c>ThemeProvider</c>), System resolves to
    /// <see cref="ThemeMode.Light"/> or <see cref="ThemeMode.Dark"/>.
    /// Before detection it falls back to <see cref="ThemeMode.Light"/>.
    /// </summary>
    ThemeMode EffectiveTheme { get; }

    /// <summary>Raised whenever <see cref="Current"/> or <see cref="EffectiveTheme"/> changes.</summary>
    event EventHandler<ThemeMode>? ThemeChanged;

    /// <summary>Switches the active theme and notifies subscribers.</summary>
    void SetTheme(ThemeMode mode);

    /// <summary>
    /// Reports the detected OS color-scheme preference (must be
    /// <see cref="ThemeMode.Light"/> or <see cref="ThemeMode.Dark"/>).
    /// Called by <c>ThemeProvider</c> when the preference is first detected and
    /// whenever it changes; apps normally never call this directly.
    /// </summary>
    void NotifySystemTheme(ThemeMode resolved);
}
