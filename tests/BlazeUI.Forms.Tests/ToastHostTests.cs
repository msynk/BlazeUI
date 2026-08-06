using BlazeUI.Components;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Integration: ToastHost renders whatever the IToastService holds and dismisses on click.
public sealed class ToastHostTests
{
    private static (BunitContext Ctx, IToastService Toasts) Create()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUIComponents();
        return (ctx, ctx.Services.GetRequiredService<IToastService>());
    }

    [Fact]
    public void Host_RendersToast_WithVariantClass_AndStatusRole()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>();

        toasts.Show("Saved!", ToastVariant.Success, durationMs: 0);

        var toast = host.WaitForElement(".blaze-toast");
        Assert.Contains("blaze-toast--success", toast.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("Saved!", toast.TextContent, StringComparison.Ordinal);
        // Live-region semantics come from the per-toast role, not the container.
        Assert.Equal("status", toast.GetAttribute("role"));
        Assert.False(host.Find(".blaze-toast-host").HasAttribute("aria-live"));
    }

    [Fact]
    public void DangerToast_UsesAssertiveAlertRole()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>();

        toasts.Danger("Boom");

        Assert.Equal("alert", host.WaitForElement(".blaze-toast").GetAttribute("role"));
    }

    [Fact]
    public void ClickingClose_DismissesToast()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>();
        toasts.Show("Dismiss me", durationMs: 0);

        host.WaitForElement(".blaze-toast__close").Click();

        Assert.Empty(host.FindAll(".blaze-toast"));
        Assert.Empty(toasts.Toasts);
    }

    [Fact]
    public void MaxVisible_LimitsStack_AndQueuedToastAppearsAfterDismiss()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>(ps => ps.Add(h => h.MaxVisible, 2));

        toasts.Show("First", durationMs: 0);
        toasts.Show("Second", durationMs: 0);
        toasts.Show("Third", durationMs: 0);

        host.WaitForAssertion(() => Assert.Equal(2, host.FindAll(".blaze-toast").Count));
        Assert.DoesNotContain("Third", host.Markup, StringComparison.Ordinal);

        // Dismissing the oldest lets the queued toast appear.
        host.FindAll(".blaze-toast__close")[0].Click();
        host.WaitForAssertion(() =>
        {
            var messages = host.FindAll(".blaze-toast .blaze-toast__message").Select(m => m.TextContent).ToArray();
            Assert.Equal(["Second", "Third"], messages);
        });
    }

    [Fact]
    public void Host_SyncsItsMaxVisible_IntoTheService()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;

        ctx.Render<ToastHost>(ps => ps.Add(h => h.MaxVisible, 2));

        Assert.Equal(2, toasts.MaxVisible);
    }

    [Fact]
    public void MaxVisibleOfZeroOrLess_IsClampedToOne_InsteadOfThrowing()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;

        // The service rejects values < 1; the host clamps instead of crashing.
        var host = ctx.Render<ToastHost>(ps => ps.Add(h => h.MaxVisible, 0));
        Assert.Equal(1, toasts.MaxVisible);

        toasts.Show("Still shown", durationMs: 0);
        Assert.Single(host.WaitForElements(".blaze-toast"));

        host.Render(ps => ps.Add(h => h.MaxVisible, -5));
        Assert.Equal(1, toasts.MaxVisible);
    }

    [Fact]
    public void QueuedToast_DoesNotExpireWhileHidden_AndShowsAfterSlotFrees()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>(ps => ps.Add(h => h.MaxVisible, 1));

        toasts.Show("Sticky", durationMs: 0);
        toasts.Show("Queued", durationMs: 100);

        // The queued toast is hidden, so its auto-dismiss timer has not started:
        // well past its nominal duration it is still waiting in the queue.
        Thread.Sleep(250);
        Assert.Equal(2, toasts.Toasts.Count);
        host.WaitForAssertion(() => Assert.DoesNotContain("Queued", host.Markup, StringComparison.Ordinal));

        // Freeing the slot promotes it; it then lives out its full duration.
        host.Find(".blaze-toast__close").Click();
        host.WaitForAssertion(() => Assert.Contains("Queued", host.Markup, StringComparison.Ordinal));
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".blaze-toast")), TimeSpan.FromSeconds(5));
        Assert.Empty(toasts.Toasts);
    }

    [Fact]
    public void Hovering_TheHost_PausesAutoDismiss_AndLeavingResumes()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.Render<ToastHost>();

        host.Find(".blaze-toast-host").MouseEnter();
        toasts.Show("Hovered", durationMs: 30);

        // While hovered the timer never starts, so the toast stays.
        Thread.Sleep(150);
        Assert.Single(toasts.Toasts);

        host.Find(".blaze-toast-host").MouseLeave();

        // On leave the toast gets its full duration again, then auto-dismisses.
        host.WaitForAssertion(() => Assert.Empty(host.FindAll(".blaze-toast")), TimeSpan.FromSeconds(5));
        Assert.Empty(toasts.Toasts);
    }
}
