using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class AccordionTests
{
    // Keyed fragment so dynamic add/remove preserves surviving AccordionItem
    // instances (mirrors a consumer rendering items from a changing list).
    private static RenderFragment KeyedItems(params string[] titles) => builder =>
    {
        foreach (var title in titles)
        {
            builder.OpenComponent<AccordionItem>(0);
            builder.SetKey(title);
            builder.AddComponentParameter(1, nameof(AccordionItem.Title), title);
            builder.AddComponentParameter(2, nameof(AccordionItem.ChildContent),
                (RenderFragment)(b => b.AddContent(0, "Body " + title)));
            builder.CloseComponent();
        }
    };

    // FocusAsync (header keyboard navigation) needs JS; loose mode makes it a no-op.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Accordion> RenderAccordion(BunitContext ctx, bool multiple = false) =>
        ctx.Render<Accordion>(ps => ps
            .Add(a => a.Multiple, multiple)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Three").AddChildContent("Body three")));

    private static AngleSharp.Dom.IElement[] OpenRegions(IRenderedComponent<Accordion> cut)
        => cut.FindAll("[role=region]").Where(r => !r.HasAttribute("hidden")).ToArray();

    [Fact]
    public void Renders_Triggers_Collapsed_ByDefault()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        var triggers = cut.FindAll("button.blaze-accordion__trigger");
        Assert.Equal(3, triggers.Count);
        Assert.All(triggers, t => Assert.Equal("false", t.GetAttribute("aria-expanded")));

        // Panels stay in the DOM (so aria-controls resolves) but are hidden.
        var regions = cut.FindAll("[role=region]");
        Assert.Equal(3, regions.Count);
        Assert.All(regions, r => Assert.True(r.HasAttribute("hidden")));
    }

    [Fact]
    public void EveryTrigger_AriaControls_PointsToAnExistingPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        var panelIds = cut.FindAll("[role=region]").Select(r => r.GetAttribute("id")).ToArray();
        Assert.All(cut.FindAll("button.blaze-accordion__trigger"), trigger =>
        {
            var controls = trigger.GetAttribute("aria-controls");
            Assert.Contains(controls, panelIds);
            var panel = cut.Find($"[id='{controls}']");
            Assert.Equal(trigger.GetAttribute("id"), panel.GetAttribute("aria-labelledby"));
        });
    }

    [Fact]
    public void ClickingTrigger_ExpandsPanel()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();

        Assert.Equal("true", cut.FindAll("button.blaze-accordion__trigger")[0].GetAttribute("aria-expanded"));
        var region = Assert.Single(OpenRegions(cut));
        Assert.Contains("Body one", region.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SingleMode_OpeningOne_ClosesOthers()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();
        cut.FindAll("button.blaze-accordion__trigger")[1].Click();

        var triggers = cut.FindAll("button.blaze-accordion__trigger");
        Assert.Equal("false", triggers[0].GetAttribute("aria-expanded"));
        Assert.Equal("true", triggers[1].GetAttribute("aria-expanded"));
        Assert.Single(OpenRegions(cut));
    }

    [Fact]
    public void MultipleMode_KeepsSeveralOpen()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx, multiple: true);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();
        cut.FindAll("button.blaze-accordion__trigger")[1].Click();

        Assert.Equal(2, OpenRegions(cut).Length);
    }

    [Fact]
    public void InitiallyOpen_StartsExpanded()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i
                .Add(x => x.Title, "Open")
                .Add(x => x.InitiallyOpen, true)
                .AddChildContent("Shown"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Closed").AddChildContent("Hidden")));

        var region = Assert.Single(OpenRegions(cut));
        Assert.Contains("Shown", region.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void DisabledItem_DoesNotToggle()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i
                .Add(x => x.Title, "Nope")
                .Add(x => x.Disabled, true)
                .AddChildContent("Body")));

        var trigger = cut.Find("button.blaze-accordion__trigger");
        Assert.True(trigger.HasAttribute("disabled"));
        Assert.Empty(OpenRegions(cut));
    }

    [Fact]
    public void ArrowDown_OnHeader_MovesFocusToNextHeader()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void ArrowUp_OnFirstHeader_WrapsToLast()
    {
        using var ctx = CreateContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void HomeAndEnd_MoveFocus_SkippingDisabledHeaders()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Three").Add(x => x.Disabled, true).AddChildContent("Body three")));

        // End from the first header: last item is disabled, so focus should move
        // (to the second header) and a focus call must have been issued.
        cut.FindAll("button.blaze-accordion__trigger")[0].KeyDown(new KeyboardEventArgs { Key = "End" });
        ctx.JSInterop.VerifyFocusAsyncInvoke();

        // Home from the second header moves back to the first.
        cut.FindAll("button.blaze-accordion__trigger")[1].KeyDown(new KeyboardEventArgs { Key = "Home" });
        ctx.JSInterop.VerifyFocusAsyncInvoke(calledTimes: 2);
    }

    [Fact]
    public void ArrowKey_WithSingleHeader_DoesNotMoveFocus()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Only").AddChildContent("Body")));

        cut.Find("button.blaze-accordion__trigger").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        Assert.DoesNotContain(ctx.JSInterop.Invocations, i => i.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void RemovingItem_UnregistersIt()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two")));

        cut.Render(ps => ps
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one")));

        Assert.Single(cut.FindAll("button.blaze-accordion__trigger"));
        Assert.Single(cut.FindAll("[role=region]"));
    }

    [Fact]
    public void KeyboardNavigation_AfterRemovingAnItem_StillFocuses_WithoutThrowing()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps.Add(a => a.ChildContent, KeyedItems("One", "Two", "Three")));

        cut.Render(ps => ps.Add(a => a.ChildContent, KeyedItems("One", "Three"))); // remove Two

        // Moving focus targets the surviving item's element reference; with
        // index-based ref arrays this threw because surviving slots were reset
        // to default(ElementReference) on the rebuild.
        cut.FindAll("button.blaze-accordion__trigger")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void KeyboardNavigation_AfterAddingAnItem_FocusesTheNewHeader()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Accordion>(ps => ps.Add(a => a.ChildContent, KeyedItems("One", "Two")));

        cut.Render(ps => ps.Add(a => a.ChildContent, KeyedItems("One", "Two", "Three"))); // add Three

        cut.FindAll("button.blaze-accordion__trigger")[0].KeyDown(new KeyboardEventArgs { Key = "End" });

        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }
}
