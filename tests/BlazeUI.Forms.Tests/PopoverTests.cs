using BlazeUI.Components;
using BlazeUI.Core.Dismiss;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class PopoverTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The popover starts the Core positioner + outside-click watch after
        // render; loose mode lets those interop calls no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Popover> RenderPopover(
        BunitContext ctx,
        Action<ComponentParameterCollectionBuilder<Popover>>? configure = null) =>
        ctx.Render<Popover>(ps =>
        {
            ps.Add(p => p.TriggerContent, "<button type=\"button\">Open</button>");
            ps.Add(p => p.ChildContent, "<p>Panel content</p>");
            configure?.Invoke(ps);
        });

    [Fact]
    public void Closed_ByDefault_WithCollapsedTriggerSemantics()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderPopover(ctx);

        Assert.Empty(cut.FindAll("[role=dialog]"));

        // The collapsed state is stamped on the focusable trigger via JS
        // (screen readers announce aria-expanded from the focused element).
        var state = Assert.Single(TriggerStateCalls(module));
        Assert.Equal(false, state.Arguments[1]);
        Assert.Null(state.Arguments[2]);
    }

    [Fact]
    public void Open_RendersNonModalDialog_AndFocusesPanel()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderPopover(ctx, ps => ps.Add(p => p.Open, true));

        var panel = cut.Find("[role=dialog]");
        // Non-modal: no aria-modal, no focus trap.
        Assert.False(panel.HasAttribute("aria-modal"));
        Assert.Equal("-1", panel.GetAttribute("tabindex"));
        Assert.Contains("Panel content", panel.TextContent, StringComparison.Ordinal);

        // The expanded state (with aria-controls pointing at the panel) is
        // stamped on the focusable trigger via JS.
        var state = Assert.Single(TriggerStateCalls(module));
        Assert.Equal(true, state.Arguments[1]);
        Assert.Equal(panel.GetAttribute("id"), state.Arguments[2]);
        Assert.False(string.IsNullOrEmpty(panel.GetAttribute("id")));

        // The panel receives focus on open.
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void TriggerClick_Toggles_WhenUncontrolled()
    {
        using var ctx = CreateContext();
        var cut = RenderPopover(ctx);

        cut.Find(".blaze-popover__trigger").Click();
        Assert.Single(cut.FindAll("[role=dialog]"));

        cut.Find(".blaze-popover__trigger").Click();
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void TriggerClick_RaisesOpenChanged_WhenControlled()
    {
        using var ctx = CreateContext();
        var observed = false;
        var cut = RenderPopover(ctx, ps => ps
            .Add(p => p.Open, false)
            .Add(p => p.OpenChanged, EventCallback.Factory.Create<bool>(this, v => observed = v)));

        cut.Find(".blaze-popover__trigger").Click();

        // Controlled: the popover only requests the change...
        Assert.True(observed);
        Assert.Empty(cut.FindAll("[role=dialog]"));

        // ...and opens when the parent flips the bound parameter.
        cut.Render(ps => ps.Add(p => p.Open, true));
        Assert.Single(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Escape_Closes_AndRefocusesTrigger()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderPopover(ctx, ps => ps.Add(p => p.Open, true));
        var focusesBefore = FocusCount(ctx);

        // Escape is handled directly on the panel.
        cut.Find("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll("[role=dialog]"));
        // The trigger is re-stamped as collapsed via JS.
        var state = TriggerStateCalls(module)[^1];
        Assert.Equal(false, state.Arguments[1]);
        // One extra FocusAsync: the trigger wrapper gets focus back.
        Assert.Equal(focusesBefore + 1, FocusCount(ctx));
    }

    [Fact]
    public void EscapeInsidePanel_DoesNotClose_AnAncestorDialog()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<BlazeUI.Core.OverlayHost>();
        var dialogVisible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => dialogVisible = v))
            .Add(d => d.Title, "Share")
            .AddChildContent<Popover>(pps => pps
                .Add(p => p.Open, true)
                .Add(p => p.TriggerContent, "<button type=\"button\">Open</button>")
                .Add(p => p.ChildContent, "<p>Panel content</p>")));

        var panel = host.WaitForElement(".blaze-popover__panel");

        // Escape on the popover panel closes only the popover: propagation is
        // stopped so the surrounding Dialog's Escape handler never sees it.
        panel.KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(host.FindAll(".blaze-popover__panel"));
        Assert.True(dialogVisible);
        Assert.Single(host.FindAll(".blaze-dialog"));
    }

    [Fact]
    public void CloseThenReopen_RunsAFreshInteropSetup_ForTheNewPanel()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderPopover(ctx);

        cut.Find(".blaze-popover__trigger").Click(); // open
        cut.Find("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" }); // close
        cut.Find(".blaze-popover__trigger").Click(); // reopen

        // Each open runs its own positioning/outside-click setup; the close in
        // between stopped the first session.
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "autoUpdatePosition"));
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "onOutsideClick"));
        Assert.Single(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void OpenPopover_RegistersOutsideClickWatch_AndPositioning()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");

        RenderPopover(ctx, ps => ps.Add(p => p.Open, true));

        module.VerifyInvoke("autoUpdatePosition");
        module.VerifyInvoke("onOutsideClick");
    }

    [Fact]
    public async Task OutsidePointerDown_ClosesThePopover()
    {
        using var ctx = CreateContext();
        var cut = RenderPopover(ctx, ps => ps.Add(p => p.Open, true));
        Assert.Single(cut.FindAll("[role=dialog]"));

        // Simulate the detector callback path (JS raises this on an outside pointerdown).
        await ((IOutsideClickListener)cut.Instance).OnOutsidePointerDownAsync();

        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    private static int FocusCount(BunitContext ctx)
        => ctx.JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

    private static List<JSRuntimeInvocation> TriggerStateCalls(BunitJSModuleInterop module)
        => [.. module.Invocations.Where(i => i.Identifier == "setPopoverTriggerState")];
}
