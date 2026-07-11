using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class AccordionTests
{
    private static IRenderedComponent<Accordion> RenderAccordion(TestContext ctx, bool multiple = false) =>
        ctx.RenderComponent<Accordion>(ps => ps
            .Add(a => a.Multiple, multiple)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Three").AddChildContent("Body three")));

    [Fact]
    public void Renders_Triggers_Collapsed_ByDefault()
    {
        using var ctx = new TestContext();
        var cut = RenderAccordion(ctx);

        var triggers = cut.FindAll("button.blaze-accordion__trigger");
        Assert.Equal(3, triggers.Count);
        Assert.All(triggers, t => Assert.Equal("false", t.GetAttribute("aria-expanded")));
        Assert.Empty(cut.FindAll("[role=region]"));
    }

    [Fact]
    public void ClickingTrigger_ExpandsPanel()
    {
        using var ctx = new TestContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();

        Assert.Equal("true", cut.FindAll("button.blaze-accordion__trigger")[0].GetAttribute("aria-expanded"));
        var region = cut.Find("[role=region]");
        Assert.Contains("Body one", region.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SingleMode_OpeningOne_ClosesOthers()
    {
        using var ctx = new TestContext();
        var cut = RenderAccordion(ctx);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();
        cut.FindAll("button.blaze-accordion__trigger")[1].Click();

        var triggers = cut.FindAll("button.blaze-accordion__trigger");
        Assert.Equal("false", triggers[0].GetAttribute("aria-expanded"));
        Assert.Equal("true", triggers[1].GetAttribute("aria-expanded"));
        Assert.Single(cut.FindAll("[role=region]"));
    }

    [Fact]
    public void MultipleMode_KeepsSeveralOpen()
    {
        using var ctx = new TestContext();
        var cut = RenderAccordion(ctx, multiple: true);

        cut.FindAll("button.blaze-accordion__trigger")[0].Click();
        cut.FindAll("button.blaze-accordion__trigger")[1].Click();

        Assert.Equal(2, cut.FindAll("[role=region]").Count);
    }

    [Fact]
    public void InitiallyOpen_StartsExpanded()
    {
        using var ctx = new TestContext();
        var cut = ctx.RenderComponent<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i
                .Add(x => x.Title, "Open")
                .Add(x => x.InitiallyOpen, true)
                .AddChildContent("Shown"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Closed").AddChildContent("Hidden")));

        Assert.Contains("Shown", cut.Find("[role=region]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void DisabledItem_DoesNotToggle()
    {
        using var ctx = new TestContext();
        var cut = ctx.RenderComponent<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i
                .Add(x => x.Title, "Nope")
                .Add(x => x.Disabled, true)
                .AddChildContent("Body")));

        var trigger = cut.Find("button.blaze-accordion__trigger");
        Assert.True(trigger.HasAttribute("disabled"));
        Assert.Empty(cut.FindAll("[role=region]"));
    }
}
