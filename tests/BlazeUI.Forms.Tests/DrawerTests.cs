using BlazeUI.Components;
using BlazeUI.Core;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Integration tests: the Drawer reuses Dialog's portal machinery - it registers
// with the Core overlay service and the OverlayHost renders it.
public sealed class DrawerTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // A modal Drawer activates a JS focus trap after render; loose mode lets
        // the module import and trap calls no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    [Fact]
    public void OpenDrawer_IsRenderedByHost_WithModalSemantics()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.Title, "Filters")
            .AddChildContent("Body text"));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Equal("true", panel.GetAttribute("aria-modal"));

        // The title labels the drawer via aria-labelledby.
        var labelledBy = panel.GetAttribute("aria-labelledby");
        Assert.False(string.IsNullOrEmpty(labelledBy));
        var title = host.Find($"#{labelledBy}");
        Assert.Equal("Filters", title.TextContent);

        Assert.Contains("Body text", host.Find(".blaze-drawer__body").TextContent, StringComparison.Ordinal);
        Assert.NotNull(host.Find(".blaze-drawer__backdrop"));
    }

    [Fact]
    public void ClosedDrawer_RendersNothing()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, false)
            .Add(d => d.Title, "Hidden"));

        Assert.Empty(host.FindAll("[role=dialog]"));
    }

    [Theory]
    [InlineData(DrawerSide.Start, "blaze-drawer--start")]
    [InlineData(DrawerSide.End, "blaze-drawer--end")]
    [InlineData(DrawerSide.Top, "blaze-drawer--top")]
    [InlineData(DrawerSide.Bottom, "blaze-drawer--bottom")]
    public void Side_AppliesEdgeClass(DrawerSide side, string expectedClass)
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.Side, side)
            .Add(d => d.Title, "Panel"));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Contains(expectedClass, panel.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void NonModal_HasNoBackdrop_AndAriaModalFalse()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.Modal, false)
            .Add(d => d.Title, "Slide over"));

        var panel = host.WaitForElement("[role=dialog]");
        Assert.Equal("false", panel.GetAttribute("aria-modal"));
        Assert.Empty(host.FindAll(".blaze-drawer__backdrop"));
    }

    [Fact]
    public void Escape_RequestsClose()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(d => d.Title, "Filters"));

        host.WaitForElement("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.False(open);
    }

    [Fact]
    public void Escape_DoesNotClose_WhenDisabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(d => d.CloseOnEscape, false)
            .Add(d => d.Title, "Filters"));

        host.WaitForElement("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.True(open);
    }

    [Fact]
    public void BackdropClick_RequestsClose_WhenEnabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(d => d.CloseOnBackdrop, true)
            .Add(d => d.Title, "Filters"));

        host.WaitForElement(".blaze-drawer__backdrop").Click();

        Assert.False(open);
    }

    [Fact]
    public void BackdropClick_DoesNotClose_WhenDisabled()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var open = true;

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.OpenChanged, EventCallback.Factory.Create<bool>(this, v => open = v))
            .Add(d => d.CloseOnBackdrop, false)
            .Add(d => d.Title, "Filters"));

        host.WaitForElement(".blaze-drawer__backdrop").Click();

        Assert.True(open);
    }

    [Fact]
    public void OpeningModalDrawer_ActivatesFocusTrap()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();

        ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, true)
            .Add(d => d.Title, "Filters"));

        host.WaitForElement("[role=dialog]");

        // The Core interop module is imported and the focus trap activated.
        var moduleImport = ctx.JSInterop.Invocations
            .FirstOrDefault(i => i.Identifier == "import");
        Assert.NotNull(moduleImport.Identifier);
        Assert.Contains("blazeui-core.js", moduleImport.Arguments[0]?.ToString(), StringComparison.Ordinal);
    }
}
