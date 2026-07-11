using BlazeUI.Core.Theming;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Core.Tests;

public sealed class ThemeServiceTests
{
    private static IThemeService CreateService(Action<Core.Configuration.BlazeUIOptions>? configure = null)
    {
        var provider = new ServiceCollection()
            .AddBlazeUICore(configure)
            .BuildServiceProvider();

        return provider.GetRequiredService<IThemeService>();
    }

    [Fact]
    public void DefaultTheme_IsSystem_WhenNotConfigured()
    {
        var service = CreateService();

        Assert.Equal(ThemeMode.System, service.Current);
    }

    [Fact]
    public void DefaultTheme_HonorsConfiguration()
    {
        var service = CreateService(o => o.DefaultTheme = ThemeMode.Amoled);

        Assert.Equal(ThemeMode.Amoled, service.Current);
    }

    [Fact]
    public void SetTheme_RaisesThemeChanged_WithNewMode()
    {
        var service = CreateService();
        ThemeMode? observed = null;
        service.ThemeChanged += (_, mode) => observed = mode;

        service.SetTheme(ThemeMode.Dark);

        Assert.Equal(ThemeMode.Dark, service.Current);
        Assert.Equal(ThemeMode.Dark, observed);
    }

    [Fact]
    public void SetTheme_DoesNotRaise_WhenModeUnchanged()
    {
        var service = CreateService(o => o.DefaultTheme = ThemeMode.Light);
        var raised = false;
        service.ThemeChanged += (_, _) => raised = true;

        service.SetTheme(ThemeMode.Light);

        Assert.False(raised);
    }
}
