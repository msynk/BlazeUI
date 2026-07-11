using BlazeUI.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Components.Tests;

public sealed class ToastServiceTests
{
    private static IToastService CreateService()
        => new ServiceCollection().AddBlazeUIComponents().BuildServiceProvider().GetRequiredService<IToastService>();

    [Fact]
    public void Show_AddsToast_AndRaisesChanged()
    {
        var toasts = CreateService();
        var raised = 0;
        toasts.Changed += () => raised++;

        toasts.Show("Hello", ToastVariant.Success, durationMs: 0);

        var toast = Assert.Single(toasts.Toasts);
        Assert.Equal("Hello", toast.Message);
        Assert.Equal(ToastVariant.Success, toast.Variant);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Convenience_Methods_SetVariant()
    {
        var toasts = CreateService();

        toasts.Warning("Careful");

        Assert.Equal(ToastVariant.Warning, Assert.Single(toasts.Toasts).Variant);
    }

    [Fact]
    public void Dismiss_RemovesToast()
    {
        var toasts = CreateService();
        toasts.Show("A", durationMs: 0);
        toasts.Show("B", durationMs: 0);
        var id = toasts.Toasts[0].Id;

        toasts.Dismiss(id);

        Assert.Equal("B", Assert.Single(toasts.Toasts).Message);
    }

    [Fact]
    public void Ids_AreUnique_AndIncreasing()
    {
        var toasts = CreateService();
        toasts.Show("A", durationMs: 0);
        toasts.Show("B", durationMs: 0);

        Assert.True(toasts.Toasts[1].Id > toasts.Toasts[0].Id);
    }

    [Fact]
    public async Task Show_WithDuration_AutoDismisses()
    {
        var toasts = CreateService();
        toasts.Show("Temporary", durationMs: 40);

        Assert.Single(toasts.Toasts);
        await Task.Delay(200);

        Assert.Empty(toasts.Toasts);
    }
}
