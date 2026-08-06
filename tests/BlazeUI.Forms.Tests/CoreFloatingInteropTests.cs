using BlazeUI.Core.Dismiss;
using BlazeUI.Core.Positioning;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Unit tests for the Core anchored-positioning and outside-click services:
// they must call the right module functions when JS is available and degrade
// to graceful no-ops when it is not (prerendering, loose bUnit interop).
public sealed class CoreFloatingInteropTests
{
    private const string ModulePath = "./_content/BlazeUI.Core/blazeui-core.js";

    private sealed class RecordingListener : IOutsideClickListener
    {
        public int Calls { get; private set; }

        public Task OnOutsidePointerDownAsync()
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    // Mimics prerendering, where JS interop calls throw InvalidOperationException.
    private sealed class UnavailableJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => throw new InvalidOperationException("JavaScript interop calls cannot be issued at this time.");

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => throw new InvalidOperationException("JavaScript interop calls cannot be issued at this time.");
    }

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    [Fact]
    public async Task Positioner_StartsAndStops_WithTheModuleFunctionNames()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule(ModulePath);
        module.Setup<long>("autoUpdatePosition", _ => true).SetResult(42);
        var positioner = ctx.Services.GetRequiredService<IAnchoredPositioner>();

        var handle = await positioner.StartAsync(default, default, "bottom", "start", 8);

        Assert.Equal(42, handle);
        module.VerifyInvoke("autoUpdatePosition");

        await positioner.StopAsync(handle);

        module.VerifyInvoke("stopAutoUpdate");
    }

    [Fact]
    public async Task Positioner_UnderLooseJs_ReturnsZeroHandle_AndStopIsANoOp()
    {
        using var ctx = CreateContext();
        var positioner = ctx.Services.GetRequiredService<IAnchoredPositioner>();

        // Loose mode returns default(long); the service treats 0 as "not started".
        var handle = await positioner.StartAsync(default, default, "top", "center", 8);

        Assert.Equal(0, handle);
        await positioner.StopAsync(handle); // must not throw
    }

    [Fact]
    public async Task Positioner_IsGracefulNoOp_WhenInteropUnavailable()
    {
        var provider = new ServiceCollection()
            .AddBlazeUICore()
            .AddSingleton<IJSRuntime>(new UnavailableJsRuntime())
            .BuildServiceProvider();
        var positioner = provider.GetRequiredService<IAnchoredPositioner>();

        var handle = await positioner.StartAsync(default, default, "bottom", "start", 8);

        Assert.Equal(0, handle);
        await positioner.StopAsync(handle); // must not throw
    }

    [Fact]
    public async Task Detector_WatchesAndStops_WithTheModuleFunctionNames()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule(ModulePath);
        module.Setup<long>("onOutsideClick", _ => true).SetResult(7);
        var detector = ctx.Services.GetRequiredService<IOutsideClickDetector>();
        var listener = new RecordingListener();

        var handle = await detector.WatchAsync(listener, default(ElementReference));

        Assert.Equal(7, handle);
        module.VerifyInvoke("onOutsideClick");

        await detector.StopAsync(handle);

        module.VerifyInvoke("offOutsideClick");
    }

    [Fact]
    public async Task Detector_UnderLooseJs_ReturnsZeroHandle_AndStopIsANoOp()
    {
        using var ctx = CreateContext();
        var detector = ctx.Services.GetRequiredService<IOutsideClickDetector>();

        var handle = await detector.WatchAsync(new RecordingListener(), default(ElementReference));

        Assert.Equal(0, handle);
        await detector.StopAsync(handle); // must not throw
    }

    [Fact]
    public async Task Detector_IsGracefulNoOp_WhenInteropUnavailable()
    {
        var provider = new ServiceCollection()
            .AddBlazeUICore()
            .AddSingleton<IJSRuntime>(new UnavailableJsRuntime())
            .BuildServiceProvider();
        var detector = provider.GetRequiredService<IOutsideClickDetector>();
        var listener = new RecordingListener();

        var handle = await detector.WatchAsync(listener, default(ElementReference));

        Assert.Equal(0, handle);
        Assert.Equal(0, listener.Calls);
        await detector.StopAsync(handle); // must not throw
    }
}
