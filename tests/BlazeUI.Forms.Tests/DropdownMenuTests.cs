using BlazeUI.Components;
using BlazeUI.Core;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class DropdownMenuTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The menu positions itself, watches outside clicks and moves focus
        // via JS interop; loose mode makes all of it a no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    // Menu: Rename (tracked), Duplicate, separator, Archive (disabled, tracked), Delete (destructive).
    private static IRenderedComponent<DropdownMenu> RenderMenu(
        BunitContext ctx,
        Action? onRename = null,
        Action? onArchive = null,
        Action<ComponentParameterCollectionBuilder<DropdownMenu>>? configure = null) =>
        ctx.Render<DropdownMenu>(ps =>
        {
            ps.Add(m => m.TriggerText, "Options");
            ps.AddChildContent<MenuItem>(i => i
                .Add(x => x.OnClick, onRename ?? (() => { }))
                .AddChildContent("Rename"));
            ps.AddChildContent<MenuItem>(i => i.AddChildContent("Duplicate"));
            ps.AddChildContent<MenuSeparator>();
            ps.AddChildContent<MenuItem>(i => i
                .Add(x => x.Disabled, true)
                .Add(x => x.OnClick, onArchive ?? (() => { }))
                .AddChildContent("Archive"));
            ps.AddChildContent<MenuItem>(i => i
                .Add(x => x.Destructive, true)
                .AddChildContent("Delete"));
            configure?.Invoke(ps);
        });

    [Fact]
    public void Trigger_IsARealButton_WithMenuButtonSemantics()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);

        var trigger = cut.Find("button.blaze-menu__trigger");
        Assert.Equal("menu", trigger.GetAttribute("aria-haspopup"));
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));
        Assert.False(string.IsNullOrEmpty(trigger.GetAttribute("aria-controls")));
        Assert.Equal("Options", trigger.TextContent.Trim());
        Assert.Empty(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void TriggerClick_OpensMenu_WithRolesWiring_AndFocusesFirstItem()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").Click();

        var trigger = cut.Find(".blaze-menu__trigger");
        var menu = cut.Find("[role=menu]");
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        Assert.Equal(menu.GetAttribute("id"), trigger.GetAttribute("aria-controls"));
        Assert.Equal(trigger.GetAttribute("id"), menu.GetAttribute("aria-labelledby"));

        var items = cut.FindAll("[role=menuitem]");
        Assert.Equal(4, items.Count);
        Assert.All(items, i => Assert.Equal("-1", i.GetAttribute("tabindex")));

        // The first item receives focus on click-open.
        ctx.JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(1, FocusCount(ctx));
    }

    [Fact]
    public void Separator_RendersWithSeparatorRole()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").Click();

        Assert.Single(cut.FindAll("[role=separator]"));
    }

    [Fact]
    public void ArrowKeys_HomeEnd_MoveFocusBetweenItems()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);
        cut.Find(".blaze-menu__trigger").Click(); // focus item 0 (1 invocation)

        var menu = cut.Find("[role=menu]");
        menu.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal(2, FocusCount(ctx));

        menu.KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        Assert.Equal(3, FocusCount(ctx));

        menu.KeyDown(new KeyboardEventArgs { Key = "Home" });
        Assert.Equal(4, FocusCount(ctx));

        menu.KeyDown(new KeyboardEventArgs { Key = "End" });
        Assert.Equal(5, FocusCount(ctx));
    }

    [Fact]
    public void TriggerArrowDown_OpensMenu_AndFocusesAnItem()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        Assert.Single(cut.FindAll("[role=menu]"));
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void TriggerArrowUp_OpensMenu()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        Assert.Single(cut.FindAll("[role=menu]"));
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void Escape_ClosesMenu_AndRefocusesTrigger()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);
        cut.Find(".blaze-menu__trigger").Click();
        var focusesBefore = FocusCount(ctx);

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(cut.FindAll("[role=menu]"));
        Assert.Equal("false", cut.Find(".blaze-menu__trigger").GetAttribute("aria-expanded"));
        // One extra FocusAsync: focus returns to the trigger.
        Assert.Equal(focusesBefore + 1, FocusCount(ctx));
    }

    [Fact]
    public void Tab_ClosesMenu_WithoutRefocusingTrigger()
    {
        using var ctx = CreateContext();
        var cut = RenderMenu(ctx);
        cut.Find(".blaze-menu__trigger").Click();
        var focusesBefore = FocusCount(ctx);

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Tab" });

        Assert.Empty(cut.FindAll("[role=menu]"));
        // Tab lets focus move on naturally - no programmatic refocus.
        Assert.Equal(focusesBefore, FocusCount(ctx));
    }

    [Fact]
    public void ItemActivation_InvokesCallback_ClosesMenu_AndRefocusesTrigger()
    {
        using var ctx = CreateContext();
        var activated = false;
        var cut = RenderMenu(ctx, onRename: () => activated = true);
        cut.Find(".blaze-menu__trigger").Click();
        var focusesBefore = FocusCount(ctx);

        cut.FindAll("[role=menuitem]")[0].Click();

        Assert.True(activated);
        Assert.Empty(cut.FindAll("[role=menu]"));
        Assert.Equal(focusesBefore + 1, FocusCount(ctx));
    }

    [Fact]
    public void DisabledItem_IsFocusableButInert()
    {
        using var ctx = CreateContext();
        var activated = false;
        var cut = RenderMenu(ctx, onArchive: () => activated = true);
        cut.Find(".blaze-menu__trigger").Click();

        var disabled = cut.FindAll("[role=menuitem]")[2];
        Assert.Equal("true", disabled.GetAttribute("aria-disabled"));
        // Focusable-but-inert per APG: no native disabled attribute.
        Assert.False(disabled.HasAttribute("disabled"));

        disabled.Click();

        Assert.False(activated);
        Assert.Single(cut.FindAll("[role=menu]")); // still open
    }

    [Fact]
    public void TriggerClick_RaisesOpenChanged_WhenControlled()
    {
        using var ctx = CreateContext();
        var observed = false;
        var cut = RenderMenu(ctx, configure: ps => ps
            .Add(m => m.Open, false)
            .Add(m => m.OpenChanged, EventCallback.Factory.Create<bool>(this, v => observed = v)));

        cut.Find(".blaze-menu__trigger").Click();

        Assert.True(observed);
        Assert.Empty(cut.FindAll("[role=menu]")); // parent owns the state

        cut.Render(ps => ps.Add(m => m.Open, true));
        Assert.Single(cut.FindAll("[role=menu]"));
    }

    [Fact]
    public void OpenMenu_RegistersPositioning_AndOutsideClickWatch()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").Click();

        module.VerifyInvoke("autoUpdatePosition");
        module.VerifyInvoke("onOutsideClick");
    }

    [Fact]
    public void EscapeInsideMenu_DoesNotClose_AnAncestorDialog()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<OverlayHost>();
        var dialogVisible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => dialogVisible = v))
            .Add(d => d.Title, "Manage")
            .AddChildContent<DropdownMenu>(mps => mps
                .Add(m => m.TriggerText, "Options")
                .Add(m => m.Open, true)
                .AddChildContent<MenuItem>(i => i.AddChildContent("Rename"))));

        var menu = host.WaitForElement("[role=menu]");

        // Escape on the menu closes only the menu: propagation is stopped so
        // the surrounding Dialog's Escape handler never sees it.
        menu.KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Empty(host.FindAll("[role=menu]"));
        Assert.True(dialogVisible);
        Assert.Single(host.FindAll(".blaze-dialog"));
    }

    [Fact]
    public void CloseThenReopen_RunsAFreshInteropSetup_ForTheNewPopup()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderMenu(ctx);

        cut.Find(".blaze-menu__trigger").Click(); // open
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "Escape" }); // close
        cut.Find(".blaze-menu__trigger").Click(); // reopen

        // Each open runs its own positioning/outside-click setup; the close in
        // between stopped the first session.
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "autoUpdatePosition"));
        Assert.Equal(2, module.Invocations.Count(i => i.Identifier == "onOutsideClick"));
        Assert.Single(cut.FindAll("[role=menu]"));
    }

    // Keyed items (the Tabs/Tab @key pattern) so remove/re-add while open
    // disposes and recreates exactly the toggled item.
    private static RenderFragment ToggleableItems(bool includeMiddle) => builder =>
    {
        void Item(string label)
        {
            builder.OpenComponent<MenuItem>(0);
            builder.SetKey(label);
            builder.AddComponentParameter(1, nameof(MenuItem.ChildContent), (RenderFragment)(b => b.AddContent(0, label)));
            builder.CloseComponent();
        }

        Item("One");
        if (includeMiddle)
        {
            Item("Two");
        }

        Item("Three");
    };

    [Fact]
    public void RemovingAnItemBeforeTheActiveOne_WhileOpen_KeepsArrowNavigationAnchored()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DropdownMenu>(ps => ps
            .Add(m => m.TriggerText, "Options")
            .Add(m => m.ChildContent, ToggleableItems(includeMiddle: true)));

        cut.Find(".blaze-menu__trigger").Click(); // open, focus "One"

        // Element reference ids are captured once per element instance, right
        // after the open render, and stay stable for the instance's lifetime.
        var idOne = cut.FindAll("[role=menuitem]")[0].GetAttribute("blazor:elementreference");
        Assert.False(string.IsNullOrEmpty(idOne));

        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "End" }); // focus "Three"

        // Remove the middle item while the menu is open.
        cut.Render(ps => ps.Add(m => m.ChildContent, ToggleableItems(includeMiddle: false)));
        Assert.Equal(2, cut.FindAll("[role=menuitem]").Count);

        // ArrowUp from "Three" must land on "One" - the active index followed
        // the removal instead of pointing one item too far (which would have
        // kept focus on "Three").
        cut.Find("[role=menu]").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        Assert.Equal(idOne, LastFocusedId(ctx));
    }

    [Fact]
    public void ReAddingAnItemWhileOpen_KeepsFocusOrderInVisualOrder()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DropdownMenu>(ps => ps
            .Add(m => m.TriggerText, "Options")
            .Add(m => m.ChildContent, ToggleableItems(includeMiddle: true)));

        cut.Find(".blaze-menu__trigger").Click(); // open

        // Remove and re-add the middle item while the menu stays open.
        cut.Render(ps => ps.Add(m => m.ChildContent, ToggleableItems(includeMiddle: false)));
        cut.Render(ps => ps.Add(m => m.ChildContent, ToggleableItems(includeMiddle: true)));
        Assert.Equal(3, cut.FindAll("[role=menuitem]").Count);

        // The re-added "Two" is a fresh element, so this render exposes its
        // newly captured element reference id.
        var idTwo = cut.FindAll("[role=menuitem]")[1].GetAttribute("blazor:elementreference");
        Assert.False(string.IsNullOrEmpty(idTwo));

        var menu = cut.Find("[role=menu]");
        menu.KeyDown(new KeyboardEventArgs { Key = "Home" });      // "One"
        menu.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" }); // must be "Two", the visual middle

        // A registration list ordered by (re-)registration time would have put
        // the re-added item last and focused "Three" here instead.
        Assert.Equal(idTwo, LastFocusedId(ctx));
    }

    private static int FocusCount(BunitContext ctx)
        => ctx.JSInterop.Invocations.Count(i => i.Identifier == "Blazor._internal.domWrapper.focus");

    private static string LastFocusedId(BunitContext ctx)
        => ((ElementReference)ctx.JSInterop.Invocations
            .Last(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]!).Id;
}
