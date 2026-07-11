using BlazeUI.Components;
using BlazeUI.Core.Theming;
using BlazeUI.DevTools;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.DevTools.Tests;

public sealed class BlazeDevToolsTests
{
    private static TestContext CreateContext()
    {
        var ctx = new TestContext();
        ctx.Services.AddBlazeUIComponents(); // registers theme, overlay and toast services
        return ctx;
    }

    [Fact]
    public void Panel_IsHidden_UntilToggled()
    {
        using var ctx = CreateContext();
        var cut = ctx.RenderComponent<BlazeDevTools>();

        Assert.Empty(cut.FindAll(".blaze-devtools__panel"));

        cut.Find(".blaze-devtools__toggle").Click();

        Assert.Single(cut.FindAll(".blaze-devtools__panel"));
    }

    [Fact]
    public void Panel_ShowsCurrentTheme()
    {
        using var ctx = CreateContext();
        var theme = ctx.Services.GetRequiredService<IThemeService>();
        theme.SetTheme(ThemeMode.Dark);

        var cut = ctx.RenderComponent<BlazeDevTools>();
        cut.Find(".blaze-devtools__toggle").Click();

        Assert.Equal("Dark", cut.Find("[data-testid=theme]").TextContent.Trim());
    }

    [Fact]
    public void ToastCount_UpdatesLive()
    {
        using var ctx = CreateContext();
        var toasts = ctx.Services.GetRequiredService<IToastService>();

        var cut = ctx.RenderComponent<BlazeDevTools>();
        cut.Find(".blaze-devtools__toggle").Click();
        Assert.Equal("0", cut.Find("[data-testid=toasts]").TextContent.Trim());

        toasts.Show("Hi", durationMs: 0);

        Assert.Equal("1", cut.Find("[data-testid=toasts]").TextContent.Trim());
    }

    [Fact]
    public void ThemeSwitcher_ChangesTheme()
    {
        using var ctx = CreateContext();
        var theme = ctx.Services.GetRequiredService<IThemeService>();

        var cut = ctx.RenderComponent<BlazeDevTools>();
        cut.Find(".blaze-devtools__toggle").Click();

        var darkButton = cut.FindAll(".blaze-devtools__themes button")
            .First(b => b.TextContent.Trim() == "Dark");
        darkButton.Click();

        Assert.Equal(ThemeMode.Dark, theme.Current);
    }
}
