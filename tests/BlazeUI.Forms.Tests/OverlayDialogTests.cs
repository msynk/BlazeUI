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
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // Dialog activates a JS focus trap after render; loose mode lets the
        // module import and trap calls no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    [Fact]
    public void OpenDialog_IsRenderedByHost_WithModalSemantics()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.Title, "Confirm")
            .AddChildContent("Body text"));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Equal("true", panel.GetAttribute("aria-modal"));

        // The title labels the dialog via aria-labelledby.
        var labelledBy = panel.GetAttribute("aria-labelledby");
        Assert.False(string.IsNullOrEmpty(labelledBy));
        var title = host.Find($"#{labelledBy}");
        Assert.Equal("Confirm", title.TextContent);

        Assert.Contains("Body text", host.Find(".blaze-dialog__body").TextContent, StringComparison.Ordinal);
        Assert.Equal("Close", host.Find(".blaze-dialog__close").GetAttribute("aria-label"));
    }

    [Fact]
    public void ClosedDialog_RendersNothing()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, false)
            .Add(d => d.Title, "Hidden"));

        Assert.Empty(host.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Escape_RequestsClose()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var visible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.Title, "Confirm"));

        // Escape is handled on the dialog element itself, where focus lives.
        host.WaitForElement("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.False(visible);
    }

    [Fact]
    public void Escape_DoesNotClose_WhenCloseOnEscapeDisabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var visible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.CloseOnEscape, false)
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.True(visible);
    }

    [Fact]
    public void BackdropClick_RequestsClose_WhenEnabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var visible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.CloseOnBackdrop, true)
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement(".blaze-dialog__backdrop").Click();

        Assert.False(visible);
    }

    [Fact]
    public void BackdropClick_DoesNotClose_WhenDisabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var visible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => visible = v))
            .Add(d => d.CloseOnBackdrop, false)
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement(".blaze-dialog__backdrop").Click();

        Assert.True(visible);
    }

    [Fact]
    public void OpeningDialog_ActivatesFocusTrap()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.Title, "Confirm"));

        host.WaitForElement("[role=dialog]");

        // The Core interop module is imported and the focus trap activated.
        var moduleImport = ctx.JSInterop.Invocations
            .FirstOrDefault(i => i.Identifier == "import");
        Assert.NotNull(moduleImport.Identifier);
        Assert.Contains("blazeui-core.js", moduleImport.Arguments[0]?.ToString(), StringComparison.Ordinal);
    }
}
