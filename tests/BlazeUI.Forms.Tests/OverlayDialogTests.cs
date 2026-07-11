using BlazeUI.Components;
using BlazeUI.Core;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Integration tests: the Dialog registers with the Core overlay service and the
// OverlayHost renders it - the two communicate only through IOverlayService.
public sealed class OverlayDialogTests
{
    private static TestContext CreateContext()
    {
        var ctx = new TestContext();
        ctx.Services.AddBlazeUICore();
        return ctx;
    }

    [Fact]
    public void OpenDialog_IsRenderedByHost_WithModalSemantics()
    {
        using var ctx = CreateContext();
        var host = ctx.RenderComponent<OverlayHost>();

        ctx.RenderComponent<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.Title, "Confirm")
            .AddChildContent("Body text"));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Equal("true", panel.GetAttribute("aria-modal"));
        Assert.Equal("Confirm", host.Find(".blaze-dialog__title").TextContent);
        Assert.Contains("Body text", host.Find(".blaze-dialog__body").TextContent, StringComparison.Ordinal);
        Assert.True(host.Find(".blaze-dialog__close").HasAttribute("autofocus"));
    }

    [Fact]
    public void ClosedDialog_RendersNothing()
    {
        using var ctx = CreateContext();
        var host = ctx.RenderComponent<OverlayHost>();

        ctx.RenderComponent<Dialog>(ps => ps
            .Add(d => d.Visible, false)
            .Add(d => d.Title, "Hidden"));

        Assert.Empty(host.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Escape_RequestsClose()
    {
        using var ctx = CreateContext();
        var host = ctx.RenderComponent<OverlayHost>();
        var visible = true;

        ctx.RenderComponent<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement(".blaze-dialog__backdrop").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.False(visible);
    }

    [Fact]
    public void BackdropClick_RequestsClose_WhenEnabled()
    {
        using var ctx = CreateContext();
        var host = ctx.RenderComponent<OverlayHost>();
        var visible = true;

        ctx.RenderComponent<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.CloseOnBackdrop, true)
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement(".blaze-dialog__backdrop").Click();

        Assert.False(visible);
    }
}
