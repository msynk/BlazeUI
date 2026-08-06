using BlazeUI.Core;
using BlazeUI.Core.Theming;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// The ThemeProvider runs a first-render interop chain (import -> getStoredTheme ->
// getSystemTheme -> Create(selfRef) -> watchSystemTheme). These verify the chain
// wires up and that teardown unwatches the system-theme listener without leaking or
// throwing (mirroring the disposed-guard the overlay components use).
public sealed class ThemeProviderTests
{
    private static BunitContext CreateContext(out Bunit.BunitJSModuleInterop module)
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        module.Setup<string?>("getStoredTheme", _ => true).SetResult(null);
        module.Setup<string>("getSystemTheme", _ => true).SetResult("light");
        // A non-zero handle so DisposeAsync's unwatch path (guarded by id != 0) runs.
        module.Setup<long>("watchSystemTheme", _ => true).SetResult(9);
        return ctx;
    }

    [Fact]
    public void FirstRender_WatchesSystemTheme()
    {
        using var ctx = CreateContext(out var module);

        ctx.Render<ThemeProvider>();

        module.VerifyInvoke("watchSystemTheme");
    }

    [Fact]
    public void Dispose_UnwatchesSystemTheme_AndDoesNotThrow()
    {
        var ctx = CreateContext(out var module);

        ctx.Render<ThemeProvider>();
        module.VerifyInvoke("watchSystemTheme");

        // Disposing the context tears the component down; that must release the
        // matchMedia listener (no leaked watcher / ref) and must not throw.
        ctx.Dispose();

        Assert.Contains(module.Invocations, i => i.Identifier == "unwatchSystemTheme");
    }
}
