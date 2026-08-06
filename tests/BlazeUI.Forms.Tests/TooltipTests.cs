using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class TooltipTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The tooltip starts the Core anchored positioner after render; loose
        // mode lets the module import and positioning calls no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Tooltip> RenderTooltip(BunitContext ctx, int delayMs = 500) =>
        ctx.Render<Tooltip>(ps => ps
            .Add(t => t.Text, "Helpful hint")
            .Add(t => t.OpenDelayMs, delayMs)
            .AddChildContent("<button type=\"button\">Trigger</button>"));

    [Fact]
    public void Closed_ByDefault_NoTooltipRole_NoDescribedBy()
    {
        using var ctx = CreateContext();
        var cut = RenderTooltip(ctx);

        Assert.Empty(cut.FindAll("[role=tooltip]"));
        Assert.False(cut.Find(".blaze-tooltip").HasAttribute("aria-describedby"));
    }

    [Fact]
    public void FocusIn_OpensImmediately_WithRole_AndDescribedByWiring()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderTooltip(ctx);

        // Keyboard focus skips the hover delay entirely (APG behavior).
        cut.Find(".blaze-tooltip").FocusIn();

        var tip = cut.Find("[role=tooltip]");
        Assert.Equal("Helpful hint", tip.TextContent.Trim());

        // While open, aria-describedby is stamped on the focusable trigger via
        // JS (screen readers announce descriptions from the focused element).
        var call = Assert.Single(DescribedByCalls(module));
        Assert.Equal(tip.GetAttribute("id"), call.Arguments[1]);
        Assert.False(string.IsNullOrEmpty(tip.GetAttribute("id")));
    }

    [Fact]
    public void Escape_Closes_AndRemovesDescribedBy()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderTooltip(ctx);
        cut.Find(".blaze-tooltip").FocusIn();
        Assert.Single(cut.FindAll("[role=tooltip]"));

        cut.Find(".blaze-tooltip").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll("[role=tooltip]"));
        // The close pass clears the stamped aria-describedby (null argument).
        var calls = DescribedByCalls(module);
        Assert.Equal(2, calls.Count);
        Assert.Null(calls[^1].Arguments[1]);
    }

    [Fact]
    public void FocusOut_Closes()
    {
        using var ctx = CreateContext();
        var cut = RenderTooltip(ctx);
        cut.Find(".blaze-tooltip").FocusIn();
        Assert.Single(cut.FindAll("[role=tooltip]"));

        cut.Find(".blaze-tooltip").FocusOut();

        Assert.Empty(cut.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void PointerEnter_HonorsOpenDelay_WhileFocusSkipsIt()
    {
        using var ctx = CreateContext();
        var cut = RenderTooltip(ctx, delayMs: 60_000);

        // The hover open is still waiting on its delay...
        cut.Find(".blaze-tooltip").PointerEnter(new PointerEventArgs());
        Assert.Empty(cut.FindAll("[role=tooltip]"));

        // ...but focus opens instantly regardless of the delay parameter.
        cut.Find(".blaze-tooltip").FocusIn();
        Assert.Single(cut.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void PointerEnter_OpensImmediately_WhenDelayIsZero()
    {
        using var ctx = CreateContext();
        var cut = RenderTooltip(ctx, delayMs: 0);

        cut.Find(".blaze-tooltip").PointerEnter(new PointerEventArgs());

        Assert.Single(cut.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void OpenTooltip_StartsAnchoredPositioning_ViaCoreModule()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderTooltip(ctx);

        cut.Find(".blaze-tooltip").FocusIn();

        module.VerifyInvoke("autoUpdatePosition");
    }

    [Fact]
    public void CloseThenReopen_RunsAFreshPositioningSetup_ForTheNewBubble()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderTooltip(ctx);

        cut.Find(".blaze-tooltip").FocusIn();  // open
        cut.Find(".blaze-tooltip").FocusOut(); // close
        cut.Find(".blaze-tooltip").FocusIn();  // reopen

        // Each open runs its own positioner session; the close in between
        // stopped the first one.
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "autoUpdatePosition"));
        Assert.Single(cut.FindAll("[role=tooltip]"));
    }

    private static List<JSRuntimeInvocation> DescribedByCalls(BunitJSModuleInterop module)
        => [.. module.Invocations.Where(i => i.Identifier == "setTriggerDescribedBy")];
}
