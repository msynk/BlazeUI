using BlazeUI.Components;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Integration: ToastHost renders whatever the IToastService holds and dismisses on click.
public sealed class ToastHostTests
{
    private static (TestContext Ctx, IToastService Toasts) Create()
    {
        var ctx = new TestContext();
        ctx.Services.AddBlazeUIComponents();
        return (ctx, ctx.Services.GetRequiredService<IToastService>());
    }

    [Fact]
    public void Host_RendersToast_WithVariantClass_AndLiveRegion()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.RenderComponent<ToastHost>();

        toasts.Show("Saved!", ToastVariant.Success, durationMs: 0);

        var toast = host.WaitForElement(".blaze-toast");
        Assert.Contains("blaze-toast--success", toast.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("Saved!", toast.TextContent, StringComparison.Ordinal);
        Assert.Equal("polite", host.Find(".blaze-toast-host").GetAttribute("aria-live"));
    }

    [Fact]
    public void ClickingClose_DismissesToast()
    {
        var (ctx, toasts) = Create();
        using var _ = ctx;
        var host = ctx.RenderComponent<ToastHost>();
        toasts.Show("Dismiss me", durationMs: 0);

        host.WaitForElement(".blaze-toast__close").Click();

        Assert.Empty(host.FindAll(".blaze-toast"));
        Assert.Empty(toasts.Toasts);
    }
}
