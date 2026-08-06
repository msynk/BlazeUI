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
        await WaitUntilAsync(() => toasts.Toasts.Count == 0);

        Assert.Empty(toasts.Toasts);
    }

    [Fact]
    public async Task ManualDismiss_CancelsPendingTimer()
    {
        var toasts = CreateService();
        toasts.Show("A", durationMs: 40);
        toasts.Show("B", durationMs: 0);
        var raised = 0;
        toasts.Changed += () => raised++;

        toasts.Dismiss(toasts.Toasts[0].Id);
        Assert.Equal(1, raised);

        // The cancelled timer must not fire a second Changed later on.
        await Task.Delay(200);
        Assert.Equal(1, raised);
        Assert.Equal("B", Assert.Single(toasts.Toasts).Message);
    }

    [Fact]
    public async Task PauseTimers_SuspendsAutoDismiss_UntilResumed()
    {
        var toasts = CreateService();
        toasts.Show("Sticky while hovered", durationMs: 40);

        toasts.PauseTimers();
        await Task.Delay(200);
        Assert.Single(toasts.Toasts);

        // Resuming restarts the full duration.
        toasts.ResumeTimers();
        await WaitUntilAsync(() => toasts.Toasts.Count == 0);
        Assert.Empty(toasts.Toasts);
    }

    [Fact]
    public async Task ShowWhilePaused_StartsTimerOnlyOnResume()
    {
        var toasts = CreateService();
        toasts.PauseTimers();
        toasts.Show("Queued", durationMs: 40);

        await Task.Delay(200);
        Assert.Single(toasts.Toasts);

        toasts.ResumeTimers();
        await WaitUntilAsync(() => toasts.Toasts.Count == 0);
        Assert.Empty(toasts.Toasts);
    }

    [Fact]
    public async Task Disposing_TheService_CancelsPendingTimers()
    {
        var provider = new ServiceCollection().AddBlazeUIComponents().BuildServiceProvider();
        var scope = provider.CreateScope();
        var toasts = scope.ServiceProvider.GetRequiredService<IToastService>();
        toasts.Show("Doomed", durationMs: 40);
        var raised = 0;
        toasts.Changed += () => raised++;

        scope.Dispose();

        await Task.Delay(200);
        Assert.Equal(0, raised); // the timer never fired after disposal
    }

    [Fact]
    public void MaxVisible_DefaultsToFive_AndRejectsNonPositiveValues()
    {
        var toasts = CreateService();

        Assert.Equal(5, toasts.MaxVisible);
        Assert.Throws<ArgumentOutOfRangeException>(() => toasts.MaxVisible = 0);
    }

    [Fact]
    public void Visible_ReturnsAtMostMaxVisible_OldestFirst()
    {
        var toasts = CreateService();
        toasts.MaxVisible = 2;
        toasts.Show("A", durationMs: 0);
        toasts.Show("B", durationMs: 0);
        toasts.Show("C", durationMs: 0);

        Assert.Equal(3, toasts.Toasts.Count);
        Assert.Equal(["A", "B"], toasts.Visible.Select(t => t.Message).ToArray());
    }

    [Fact]
    public void ChangingMaxVisible_RaisesChanged_OnlyWhenDifferent()
    {
        var toasts = CreateService();
        var raised = 0;
        toasts.Changed += () => raised++;

        toasts.MaxVisible = 3;
        Assert.Equal(1, raised);

        toasts.MaxVisible = 3;
        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task QueuedToast_DoesNotExpire_WhileHidden()
    {
        var toasts = CreateService();
        toasts.MaxVisible = 1;
        toasts.Show("Sticky", durationMs: 0);
        toasts.Show("Queued", durationMs: 40);

        // The queued toast's timer must not start while it is hidden.
        await Task.Delay(200);
        Assert.Equal(2, toasts.Toasts.Count);
        Assert.Equal("Sticky", Assert.Single(toasts.Visible).Message);

        // Once a slot frees, the queued toast becomes visible and its full
        // duration starts counting from that moment.
        toasts.Dismiss(toasts.Toasts[0].Id);
        Assert.Equal("Queued", Assert.Single(toasts.Visible).Message);
        await WaitUntilAsync(() => toasts.Toasts.Count == 0);
    }

    [Fact]
    public async Task ShrinkingMaxVisible_StopsTheHiddenToastsTimer()
    {
        var toasts = CreateService();
        toasts.Show("Pinned", durationMs: 0);
        toasts.Show("Fleeting", durationMs: 40);

        // Both visible at first; shrinking pushes "Fleeting" back into the queue
        // and cancels its running timer.
        toasts.MaxVisible = 1;

        await Task.Delay(200);
        Assert.Equal(2, toasts.Toasts.Count);
    }

    [Fact]
    public async Task ResumeTimers_OnlyStartsTimers_ForVisibleToasts()
    {
        var toasts = CreateService();
        toasts.MaxVisible = 1;
        toasts.PauseTimers();
        toasts.Show("First", durationMs: 40);
        toasts.Show("Second", durationMs: 40);

        toasts.ResumeTimers();

        // First expires, then Second becomes visible and expires in turn.
        await WaitUntilAsync(() => toasts.Toasts.Count == 0);
    }

    [Fact]
    public void Toast_CarriesItsDuration()
    {
        var toasts = CreateService();
        toasts.Show("A", durationMs: 1234);

        Assert.Equal(1234, Assert.Single(toasts.Toasts).DurationMs);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(20);
        }

        Assert.True(condition());
    }
}
