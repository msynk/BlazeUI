using BlazeUI.Core.Overlays;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Core.Tests;

public sealed class OverlayServiceTests
{
    private static IOverlayService CreateService()
        => new ServiceCollection().AddBlazeUICore().BuildServiceProvider().GetRequiredService<IOverlayService>();

    private static readonly RenderFragment Empty = _ => { };

    [Fact]
    public void Add_RegistersOverlay_AndRaisesChanged()
    {
        var service = CreateService();
        var raised = 0;
        service.Changed += () => raised++;

        var handle = service.Add(Empty);

        Assert.Single(service.Overlays);
        Assert.Same(handle, service.Overlays[0]);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Remove_UnregistersOverlay_AndRaisesChanged()
    {
        var service = CreateService();
        var handle = service.Add(Empty);
        var raised = 0;
        service.Changed += () => raised++;

        service.Remove(handle);

        Assert.Empty(service.Overlays);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Add_PreservesInsertionOrder()
    {
        var service = CreateService();

        var first = service.Add(Empty);
        var second = service.Add(Empty);

        Assert.Equal(new[] { first, second }, service.Overlays);
    }

    [Fact]
    public void Remove_UnknownHandle_DoesNothing()
    {
        var service = CreateService();
        service.Add(Empty);

        // Subscribe only after setup so we observe just the Remove below.
        var raised = 0;
        service.Changed += () => raised++;

        var foreign = CreateService().Add(Empty); // a handle from a different service
        service.Remove(foreign);

        Assert.Single(service.Overlays); // the real overlay is untouched
        Assert.Equal(0, raised);         // no change event was raised
    }
}
