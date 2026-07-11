namespace BlazeUI.Core.Theming;

/// <summary>
/// Coordinates the active <see cref="ThemeMode"/> across a BlazeUI application.
/// Registered as a scoped service by <c>AddBlazeUICore</c>.
/// </summary>
public interface IThemeService
{
    /// <summary>The currently active theme.</summary>
    ThemeMode Current { get; }

    /// <summary>Raised whenever <see cref="Current"/> changes.</summary>
    event EventHandler<ThemeMode>? ThemeChanged;

    /// <summary>Switches the active theme and notifies subscribers.</summary>
    void SetTheme(ThemeMode mode);
}
