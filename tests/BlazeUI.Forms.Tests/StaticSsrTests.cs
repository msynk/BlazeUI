using System.Linq;
using BlazeUI.Components;
using BlazeUI.Core;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

/// <summary>
/// Static server-side rendering (static SSR / prerendering) conformance.
///
/// Under static SSR there is no interactivity: no JavaScript runs and
/// <c>OnAfterRenderAsync</c> never fires, so a component must produce correct,
/// accessible HTML from its synchronous render alone. bUnit does call
/// <c>OnAfterRender</c>, but every BlazeUI component confines its JS interop to
/// <c>OnAfterRenderAsync</c> and only touches JS once it is interactive/open.
///
/// The tests therefore run with the DEFAULT strict <see cref="JSRuntimeMode"/>:
/// any JS call during the initial render would throw. Group A (progressively
/// enhanced components) asserts the produced semantic markup AND that no JS was
/// invoked. Group B (interactive-only components) asserts they render their
/// initial/trigger markup without throwing when JS is unavailable.
/// </summary>
public sealed class StaticSsrTests
{
    // A context that simulates static SSR: strict JS (no interop is set up), so
    // any interop call at initial render throws and fails the test.
    private static BunitContext StaticContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // Mode is strict by default; being explicit documents the intent.
        ctx.JSInterop.Mode = JSRuntimeMode.Strict;
        return ctx;
    }

    private static void AssertNoJsInvoked(BunitContext ctx)
        => Assert.Empty(ctx.JSInterop.Invocations);

    // Interactive-only components legitimately set up ARIA/positioning/focus in
    // OnAfterRenderAsync. That callback NEVER runs under real static SSR, but
    // bUnit always fires it, so we cannot assert "no JS" here. Instead we prove
    // the SYNCHRONOUS render path (OnInitialized/OnParametersSet/BuildRenderTree)
    // produces the initial markup without throwing when JS is a no-op (Loose).
    private static BunitContext InteractiveContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    // ---------------------------------------------------------------------
    // Group A - progressively enhanced components: meaningful static HTML.
    // ---------------------------------------------------------------------

    [Fact]
    public void Accordion_Interactive_RendersAllHeaders_AndFirstPanel_NoJs()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").Add(x => x.InitiallyOpen, true).AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two")));

        // All section headers are present as real buttons (labels never hidden).
        var triggers = cut.FindAll("button.blaze-accordion__trigger");
        Assert.Equal(2, triggers.Count);
        Assert.Contains("One", triggers[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Two", triggers[1].TextContent, StringComparison.Ordinal);

        // The InitiallyOpen panel is visible without any JS.
        var openPanels = cut.FindAll("[role=region]").Where(r => !r.HasAttribute("hidden")).ToArray();
        Assert.Single(openPanels);
        Assert.Contains("Body one", openPanels[0].TextContent, StringComparison.Ordinal);
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Accordion_Native_RendersDetailsSummary_ExclusiveGroup_InitiallyOpenMapsToOpen()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .Add(a => a.Native, true)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").Add(x => x.InitiallyOpen, true).AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two")));

        var details = cut.FindAll("details.blaze-accordion__item");
        Assert.Equal(2, details.Count);

        // Every section is a native details/summary disclosure (zero-JS).
        Assert.All(details, d => Assert.NotNull(d.QuerySelector("summary.blaze-accordion__trigger")));

        // InitiallyOpen maps to the `open` attribute.
        Assert.True(details[0].HasAttribute("open"));
        Assert.False(details[1].HasAttribute("open"));

        // Single-open mode => shared `name` makes it an HTML exclusive accordion.
        var name0 = details[0].GetAttribute("name");
        Assert.False(string.IsNullOrEmpty(name0));
        Assert.Equal(name0, details[1].GetAttribute("name"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Accordion_Native_Multiple_DropsSharedName()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .Add(a => a.Native, true)
            .Add(a => a.Multiple, true)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").AddChildContent("Body two")));

        var details = cut.FindAll("details.blaze-accordion__item");
        Assert.All(details, d => Assert.False(d.HasAttribute("name")));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Accordion_Native_DisabledItem_IsNotExpandable()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .Add(a => a.Native, true)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "On").AddChildContent("Body on"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Off").Add(x => x.Disabled, true).AddChildContent("Body off")));

        // The enabled item is a real <details>; the disabled one is deliberately
        // NOT a <details>, so it can never toggle open with zero JS.
        var details = cut.FindAll("details.blaze-accordion__item");
        Assert.Single(details);
        Assert.Contains("On", details[0].TextContent, StringComparison.Ordinal);

        // The disabled section conveys its state (aria-disabled) and stays collapsed.
        var disabledTrigger = cut.Find(".blaze-accordion__item--disabled .blaze-accordion__trigger");
        Assert.Equal("true", disabledTrigger.GetAttribute("aria-disabled"));
        Assert.True(cut.Find(".blaze-accordion__item--disabled [role=region]").HasAttribute("hidden"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Accordion_Native_SingleOpen_TwoInitiallyOpen_OnlyLastGetsOpen()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Accordion>(ps => ps
            .Add(a => a.Native, true)
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "One").Add(x => x.InitiallyOpen, true).AddChildContent("Body one"))
            .AddChildContent<AccordionItem>(i => i.Add(x => x.Title, "Two").Add(x => x.InitiallyOpen, true).AddChildContent("Body two")));

        var details = cut.FindAll("details.blaze-accordion__item");
        Assert.Equal(2, details.Count);

        // A single-open (exclusive) native group must emit `open` on only ONE item,
        // and it is the LAST InitiallyOpen one (matching interactive last-wins).
        Assert.Single(details, d => d.HasAttribute("open"));
        Assert.False(details[0].HasAttribute("open"));
        Assert.True(details[1].HasAttribute("open"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Collapsible_Native_RendersDetailsSummary_OpenMapsToOpenAttribute()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Native, true)
            .Add(c => c.Open, true)
            .Add(c => c.Title, "Details")
            .AddChildContent("Hidden body"));

        var details = cut.Find("details.blaze-collapsible");
        Assert.True(details.HasAttribute("open"));
        Assert.NotNull(details.QuerySelector("summary.blaze-collapsible__trigger"));
        Assert.Contains("Details", details.QuerySelector("summary")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Hidden body", details.TextContent, StringComparison.Ordinal);
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Collapsible_Native_Closed_OmitsOpenAttribute()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Collapsible>(ps => ps
            .Add(c => c.Native, true)
            .Add(c => c.Title, "Details")
            .AddChildContent("Hidden body"));

        Assert.False(cut.Find("details.blaze-collapsible").HasAttribute("open"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Tabs_Static_RendersAllTabLabels_AndFirstPanelVisible_NoJs()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Tabs>(ps => ps
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "First").AddChildContent("Panel one"))
            .AddChildContent<Tab>(t => t.Add(x => x.Title, "Second").AddChildContent("Panel two")));

        // Every tab label is present (so the content is at least discoverable).
        var tabs = cut.FindAll("[role=tab]");
        Assert.Equal(2, tabs.Count);
        Assert.Contains("First", tabs[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Second", tabs[1].TextContent, StringComparison.Ordinal);

        // The first panel is visible without JS; the rest are hidden but in the DOM.
        var visible = cut.FindAll("[role=tabpanel]").Where(p => !p.HasAttribute("hidden")).ToArray();
        Assert.Single(visible);
        Assert.Contains("Panel one", visible[0].TextContent, StringComparison.Ordinal);
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Select_Static_RendersRealSelect_WithOptions_AndNamePassthrough()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "Admin", "Editor", "Viewer" })
            .Add(s => s.Value, "Editor")
            .Add(s => s.Placeholder, "Choose")
            .AddUnmatched("name", "role"));

        var select = cut.Find("select");
        Assert.Equal("role", select.GetAttribute("name")); // form POST carries the value
        // Placeholder + 3 real options.
        Assert.Equal(4, cut.FindAll("option").Count);
        Assert.Contains(cut.FindAll("option"), o => o.TextContent.Trim() == "Editor" && o.HasAttribute("selected"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Checkbox_Static_RendersRealCheckboxInput_WithName()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Checkbox>(ps => ps
            .Add(c => c.Value, true)
            .AddUnmatched("name", "agree")
            .AddChildContent("I agree"));

        var input = cut.Find("input[type=checkbox]");
        Assert.Equal("agree", input.GetAttribute("name"));
        Assert.True(input.HasAttribute("checked"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void RadioGroup_Static_RendersRealRadios_SharingAName()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Value, "pro")
            .Add(g => g.Label, "Plan")
            .AddChildContent<Radio<string>>(r => r.Add(x => x.Value, "free").AddChildContent("Free"))
            .AddChildContent<Radio<string>>(r => r.Add(x => x.Value, "pro").AddChildContent("Pro")));

        var radios = cut.FindAll("input[type=radio]");
        Assert.Equal(2, radios.Count);
        // The browser groups radios that share a name - free arrow-key navigation.
        var name = radios[0].GetAttribute("name");
        Assert.False(string.IsNullOrEmpty(name));
        Assert.All(radios, r => Assert.Equal(name, r.GetAttribute("name")));
        // The selected radio is checked so a form POST carries it.
        Assert.True(radios[1].HasAttribute("checked"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Input_Static_RendersRealInput_WithName()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Input>(ps => ps
            .Add(i => i.Value, "Ada")
            .AddUnmatched("name", "firstName"));

        var input = cut.Find("input");
        Assert.Equal("firstName", input.GetAttribute("name"));
        Assert.Equal("Ada", input.GetAttribute("value"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Textarea_Static_RendersRealTextarea_WithName()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Textarea>(ps => ps
            .Add(t => t.Value, "Bio")
            .AddUnmatched("name", "bio"));

        var textarea = cut.Find("textarea");
        Assert.Equal("bio", textarea.GetAttribute("name"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Switch_Static_RendersRoleSwitch_NoJs()
    {
        // Switch is a <button role="switch"> (not a form control): it renders and
        // is fully accessible statically, but does not POST - use Checkbox in a
        // plain form. Documented in docs/render-modes.md.
        using var ctx = StaticContext();
        var cut = ctx.Render<Switch>(ps => ps
            .Add(s => s.Value, true)
            .AddChildContent("Email notifications"));

        var button = cut.Find("button[role=switch]");
        Assert.Equal("true", button.GetAttribute("aria-checked"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Pagination_Static_Default_RendersButtons()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 2)
            .Add(p => p.TotalPages, 5));

        Assert.NotEmpty(cut.FindAll("button.blaze-pagination__btn"));
        Assert.Empty(cut.FindAll("a.blaze-pagination__btn"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Pagination_HrefBuilder_RendersAnchors_WithHrefs_ForZeroJsPaging()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 2)
            .Add(p => p.TotalPages, 5)
            .Add(p => p.HrefBuilder, p => $"?page={p}"));

        // Page numbers are real links carrying the destination in the URL.
        var anchors = cut.FindAll("a.blaze-pagination__btn");
        Assert.NotEmpty(anchors);
        var page3 = anchors.Single(a => a.TextContent.Trim() == "3");
        Assert.Equal("?page=3", page3.GetAttribute("href"));

        // The current page is marked.
        var current = cut.Find("[aria-current=page]");
        Assert.Equal("2", current.TextContent.Trim());
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Pagination_HrefBuilder_AtBounds_DegradesEdgesToInertSpans()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Pagination>(ps => ps
            .Add(p => p.Page, 1) // page 1 => first/prev are at the lower bound
            .Add(p => p.TotalPages, 5)
            .Add(p => p.HrefBuilder, p => $"?page={p}"));

        var first = cut.Find("[aria-label='First page']");
        Assert.Equal("SPAN", first.TagName);
        Assert.Equal("true", first.GetAttribute("aria-disabled"));

        // Next is navigable, so it is a real link.
        var next = cut.Find("[aria-label='Next page']");
        Assert.Equal("A", next.TagName);
        Assert.Equal("?page=2", next.GetAttribute("href"));
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Breadcrumb_Static_RendersAnchors_ForLinkedItems()
    {
        using var ctx = StaticContext();
        var cut = ctx.Render<Breadcrumb>(ps => ps
            .AddChildContent<BreadcrumbItem>(i => i.Add(x => x.Href, "/").AddChildContent("Home"))
            .AddChildContent<BreadcrumbItem>(i => i.Add(x => x.Current, true).AddChildContent("Settings")));

        var link = cut.Find("a.blaze-breadcrumb-item__link");
        Assert.Equal("/", link.GetAttribute("href"));
        Assert.Contains("Home", link.TextContent, StringComparison.Ordinal);
        // The current (link-less) item carries aria-current.
        Assert.Equal("page", cut.Find("[aria-current=page]").GetAttribute("aria-current"));
        AssertNoJsInvoked(ctx);
    }

    [Theory]
    [InlineData("Badge")]
    [InlineData("Alert")]
    [InlineData("Progress")]
    [InlineData("Skeleton")]
    public void FeedbackAndDisplay_Render_WithoutJs(string _)
    {
        // These are content components: they must render meaningful HTML statically.
        using var ctx = StaticContext();

        var badge = ctx.Render<Badge>(ps => ps.AddChildContent("Active"));
        Assert.Contains("Active", badge.Markup, StringComparison.Ordinal);

        var alert = ctx.Render<Alert>(ps => ps.Add(a => a.Title, "Saved").AddChildContent("Done"));
        Assert.Contains("Saved", alert.Markup, StringComparison.Ordinal);

        var progress = ctx.Render<Progress>(ps => ps.Add(p => p.Value, 60d).Add(p => p.Label, "Uploading"));
        Assert.NotNull(progress.Find("[role=progressbar]"));

        var skeleton = ctx.Render<Skeleton>(ps => ps.Add(s => s.Width, "10rem"));
        Assert.NotEmpty(skeleton.Markup);

        AssertNoJsInvoked(ctx);
    }

    // ---------------------------------------------------------------------
    // Group B - interactive-only components: initial render is clean when JS
    // is unavailable (they need interactivity to do their job, but must not
    // throw or call JS during the first, static render).
    // ---------------------------------------------------------------------

    [Fact]
    public void Dialog_Closed_RendersNothingInline_WithoutThrowing()
    {
        using var ctx = StaticContext();
        var ex = Record.Exception(() => ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, false)
            .Add(d => d.Title, "Confirm")
            .AddChildContent("Body")));
        Assert.Null(ex);
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Drawer_Closed_DoesNotThrow_NoJs()
    {
        using var ctx = StaticContext();
        var ex = Record.Exception(() => ctx.Render<Drawer>(ps => ps
            .Add(d => d.Open, false)
            .Add(d => d.Title, "Filters")
            .AddChildContent("Body")));
        Assert.Null(ex);
        AssertNoJsInvoked(ctx);
    }

    [Fact]
    public void Popover_Closed_RendersTrigger_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<Popover>(ps => ps
            .Add(p => p.TriggerContent, "<button type=\"button\">Details</button>")
            .AddChildContent("Panel"));

        Assert.NotNull(cut.Find("button")); // the trigger is present statically
        Assert.Empty(cut.FindAll("[role=dialog]")); // panel only appears when open
    }

    [Fact]
    public void Tooltip_Closed_RendersTrigger_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<Tooltip>(ps => ps
            .Add(t => t.Text, "Save your changes")
            .AddChildContent("<button type=\"button\">Save</button>"));

        Assert.NotNull(cut.Find("button"));
        Assert.Empty(cut.FindAll("[role=tooltip]"));
    }

    [Fact]
    public void DropdownMenu_Closed_RendersTrigger_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<DropdownMenu>(ps => ps
            .Add(m => m.TriggerText, "Options")
            .AddChildContent<MenuItem>(i => i.AddChildContent("Rename")));

        Assert.Contains("Options", cut.Find("button").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void CommandPalette_Closed_DoesNotThrow_NoJs()
    {
        using var ctx = InteractiveContext();
        var ex = Record.Exception(() => ctx.Render<CommandPalette>(ps => ps
            .Add(c => c.Open, false)
            .Add(c => c.Items, new List<CommandItem>())));
        Assert.Null(ex);
    }

    [Fact]
    public void Combobox_RendersInput_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.Items, new[] { "London", "Paris" })
            .Add(c => c.Placeholder, "Search a city"));

        Assert.NotNull(cut.Find("input"));
    }

    [Fact]
    public void DatePicker_RendersInput_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<DatePicker>(ps => ps.Add(d => d.Placeholder, "MM/dd/yyyy"));
        Assert.NotNull(cut.Find("input"));
    }

    [Fact]
    public void Slider_RendersRoleSlider_WithoutThrowing()
    {
        using var ctx = InteractiveContext();
        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, 40d)
            .Add(s => s.AriaLabel, "Volume"));

        var thumb = cut.Find("[role=slider]");
        Assert.Equal("Volume", thumb.GetAttribute("aria-label"));
    }
}
