using BlazeUI.Core.Configuration;

namespace BlazeUI.Core.Theming;

/// <summary>
/// Default in-memory <see cref="IThemeService"/>. Persistence and OS-preference
/// detection are layered on by <c>BlazeUI.Themes</c>.
/// </summary>
internal sealed class ThemeService : IThemeService
{
    public ThemeService(BlazeUIOptions options) => Current = options.DefaultTheme;

    public ThemeMode Current { get; private set; }

    public event EventHandler<ThemeMode>? ThemeChanged;

    public void SetTheme(ThemeMode mode)
    {
        if (mode == Current)
        {
            return;
        }

        Current = mode;
        ThemeChanged?.Invoke(this, mode);
    }
}
