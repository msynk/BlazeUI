using BlazeUI.Core.Configuration;

namespace BlazeUI.Core.Theming;

/// <summary>
/// Default in-memory <see cref="IThemeService"/>. OS-preference detection and
/// persistence are driven by <c>ThemeProvider</c> through
/// <see cref="NotifySystemTheme"/> and the theme-change event.
/// </summary>
internal sealed class ThemeService : IThemeService
{
    private ThemeMode _systemResolved = ThemeMode.Light;

    public ThemeService(BlazeUIOptions options) => Current = options.DefaultTheme;

    public ThemeMode Current { get; private set; }

    public ThemeMode EffectiveTheme => Current == ThemeMode.System ? _systemResolved : Current;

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

    public void NotifySystemTheme(ThemeMode resolved)
    {
        if (resolved is not (ThemeMode.Light or ThemeMode.Dark))
        {
            throw new ArgumentOutOfRangeException(
                nameof(resolved), resolved, "The OS preference resolves to Light or Dark only.");
        }

        if (_systemResolved == resolved)
        {
            return;
        }

        _systemResolved = resolved;
        if (Current == ThemeMode.System)
        {
            ThemeChanged?.Invoke(this, Current);
        }
    }
}
