using BlazeUI.Components;
using BlazeUI.Core;
using BlazeUI.Core.Dismiss;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class ComboboxTests
{
    private static readonly string[] Fruit = ["Apple", "Apricot", "Banana"];

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The combobox positions its listbox and watches outside clicks via JS
        // interop; loose mode makes all of it a no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Combobox<string>> RenderCombobox(
        BunitContext ctx,
        Action<ComponentParameterCollectionBuilder<Combobox<string>>>? configure = null) =>
        ctx.Render<Combobox<string>>(ps =>
        {
            ps.Add(c => c.Items, Fruit);
            configure?.Invoke(ps);
        });

    [Fact]
    public void Input_HasComboboxSemantics_AndIsCollapsedByDefault()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        var input = cut.Find("input[role=combobox]");
        Assert.Equal("list", input.GetAttribute("aria-autocomplete"));
        Assert.Equal("false", input.GetAttribute("aria-expanded"));
        Assert.Equal("listbox", input.GetAttribute("aria-haspopup"));
        Assert.False(string.IsNullOrEmpty(input.GetAttribute("aria-controls")));
        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void Typing_OpensListbox_FiltersOptions_AndWiresAriaControls()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("Ap");

        var input = cut.Find("input[role=combobox]");
        var listbox = cut.Find("[role=listbox]");
        Assert.Equal("true", input.GetAttribute("aria-expanded"));
        Assert.Equal(listbox.GetAttribute("id"), input.GetAttribute("aria-controls"));

        // "Ap" matches Apple and Apricot, not Banana.
        var options = cut.FindAll("[role=option]");
        Assert.Equal(2, options.Count);
        Assert.Equal("Apple", options[0].TextContent);
        Assert.Equal("Apricot", options[1].TextContent);
    }

    [Fact]
    public void ArrowKeys_MoveActiveOption_ViaAriaActivedescendant_WithoutMovingFocus()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("a"); // all three contain "a"

        // Filtering makes the first option active.
        var listbox = cut.Find("[role=listbox]");
        var optionIds = cut.FindAll("[role=option]").Select(o => o.GetAttribute("id")!).ToArray();
        Assert.Equal(optionIds[0], cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant"));

        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal(optionIds[1], cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant"));

        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        Assert.Equal(optionIds[0], cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant"));

        // ArrowUp from the first option wraps to the last.
        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        Assert.Equal(optionIds[2], cut.Find("input[role=combobox]").GetAttribute("aria-activedescendant"));

        // The active option carries aria-selected only when it equals Value; the
        // roving highlight is aria-activedescendant, never DOM focus.
        Assert.DoesNotContain(ctx.JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
    }

    [Fact]
    public void Enter_SelectsActiveOption_ClosesList_UpdatesText_AndRaisesValueChanged()
    {
        using var ctx = CreateContext();
        string? selected = null;
        var cut = RenderCombobox(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v)));

        cut.Find("input[role=combobox]").Input("Ap"); // active = Apple
        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal("Apple", selected);
        Assert.Empty(cut.FindAll("[role=listbox]"));
        Assert.Equal("Apple", cut.Find("input[role=combobox]").GetAttribute("value"));
        Assert.Equal("false", cut.Find("input[role=combobox]").GetAttribute("aria-expanded"));
    }

    [Fact]
    public void Escape_ClosesTheList_Then_ClearsTheInput()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("Ap");
        Assert.Single(cut.FindAll("[role=listbox]"));

        // First Escape closes the list, keeping the typed text.
        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(cut.FindAll("[role=listbox]"));
        Assert.Equal("Ap", cut.Find("input[role=combobox]").GetAttribute("value"));

        // Second Escape (list already closed) clears the input.
        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Equal(string.Empty, cut.Find("input[role=combobox]").GetAttribute("value"));
    }

    [Fact]
    public void ClickingAnOption_SelectsIt_AndClosesTheList()
    {
        using var ctx = CreateContext();
        string? selected = null;
        var cut = RenderCombobox(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v)));

        cut.Find("input[role=combobox]").Input("Ap");
        cut.FindAll("[role=option]")[1].Click(); // Apricot

        Assert.Equal("Apricot", selected);
        Assert.Empty(cut.FindAll("[role=listbox]"));
        Assert.Equal("Apricot", cut.Find("input[role=combobox]").GetAttribute("value"));
    }

    // P1-2: Combobox is controlled/uncontrolled like DatePicker - it never writes
    // its own Value parameter. With a fixed Value and no ValueChanged, a selection
    // must survive a parent re-render instead of being reverted to the fixed Value.
    [Fact]
    public void FixedValue_WithoutValueChanged_KeepsSelection_OnParentReRender()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.Items, Fruit)
            .Add(c => c.Value, "Apple")); // fixed, no ValueChanged handler

        Assert.Equal("Apple", cut.Find("input[role=combobox]").GetAttribute("value"));

        cut.Find("input[role=combobox]").Input("Ban");
        cut.FindAll("[role=option]")[0].Click(); // Banana
        Assert.Equal("Banana", cut.Find("input[role=combobox]").GetAttribute("value"));

        // Parent re-renders with the same fixed Value; the selection must not revert.
        cut.Render(ps => ps
            .Add(c => c.Items, Fruit)
            .Add(c => c.Value, "Apple"));

        Assert.Equal("Banana", cut.Find("input[role=combobox]").GetAttribute("value"));
    }

    // P1-2: with @bind-Value (ValueChanged echoing back into Value), selecting still
    // works and raises ValueChanged exactly once.
    [Fact]
    public void BoundValue_SelectingItem_ReflectsSelection_AndRaisesValueChangedOnce()
    {
        using var ctx = CreateContext();
        string? bound = null;
        var raised = 0;

        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.Items, Fruit)
            .Add(c => c.Value, bound)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v =>
            {
                bound = v;
                raised++;
            })));

        cut.Find("input[role=combobox]").Input("Ban");
        cut.FindAll("[role=option]")[0].Click(); // Banana

        Assert.Equal("Banana", bound);
        Assert.Equal(1, raised);

        // Echo the new bound value back through Value, as @bind-Value does.
        cut.Render(ps => ps
            .Add(c => c.Items, Fruit)
            .Add(c => c.Value, bound)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v =>
            {
                bound = v;
                raised++;
            })));

        Assert.Equal("Banana", cut.Find("input[role=combobox]").GetAttribute("value"));
        Assert.Equal(1, raised);
    }

    [Fact]
    public void SelectedOption_CarriesAriaSelected()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx, ps => ps.Add(c => c.Value, "Banana"));

        cut.Find("input[role=combobox]").Input("a"); // shows all three

        var options = cut.FindAll("[role=option]");
        Assert.Equal("false", options[0].GetAttribute("aria-selected")); // Apple
        Assert.Equal("true", options[2].GetAttribute("aria-selected"));   // Banana
    }

    [Fact]
    public void OpeningTheList_RegistersPositioning_AndOutsideClickWatch()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("Ap");

        module.VerifyInvoke("autoUpdatePosition");
        module.VerifyInvoke("onOutsideClick");
    }

    [Fact]
    public async Task OutsidePointerDown_ClosesTheList()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("Ap");
        Assert.Single(cut.FindAll("[role=listbox]"));

        // Simulate the detector callback path (JS raises this on an outside pointerdown).
        await ((IOutsideClickListener)cut.Instance).OnOutsidePointerDownAsync();

        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void NoMatches_ShowsNoResultsText_AndNoOptions()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("zzz");

        Assert.Empty(cut.FindAll("[role=option]"));
        Assert.Contains("No results", cut.Find(".blaze-combobox__status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NoResultsText_IsCustomizable()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx, ps => ps.Add(c => c.NoResultsText, "Nothing here"));

        cut.Find("input[role=combobox]").Input("zzz");

        Assert.Contains("Nothing here", cut.Find(".blaze-combobox__status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Disabled_RendersDisabledInput_AndDoesNotOpen()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx, ps => ps.Add(c => c.Disabled, true));

        var input = cut.Find("input[role=combobox]");
        Assert.True(input.HasAttribute("disabled"));

        input.Click();
        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void CustomFilter_OverridesTheDefault()
    {
        using var ctx = CreateContext();
        // Prefix match instead of the default Contains.
        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.Items, Fruit)
            .Add(c => c.Filter, (item, text) => item.StartsWith(text, StringComparison.OrdinalIgnoreCase)));

        cut.Find("input[role=combobox]").Input("an"); // Banana contains "an" but starts with "Ba"

        Assert.Empty(cut.FindAll("[role=option]"));
    }

    [Fact]
    public void FormField_SuppliesId_DescribedBy_Required_AndInvalid()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "City")
            .Add(f => f.For, "city")
            .Add(f => f.Required, true)
            .Add(f => f.Error, "Pick a city")
            .AddChildContent<Combobox<string>>(cb => cb.Add(c => c.Items, Fruit)));

        var input = cut.Find("input[role=combobox]");
        Assert.Equal("city", input.GetAttribute("id"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("city-error", input.GetAttribute("aria-describedby"));
    }

    [Fact]
    public void ExplicitInvalid_AppliesErrorState()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx, ps => ps.Add(c => c.Invalid, true));

        var input = cut.Find("input[role=combobox]");
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", input.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutAllowCustomValue_UnmatchedText_RevertsOnBlur()
    {
        using var ctx = CreateContext();
        var cut = RenderCombobox(ctx);

        cut.Find("input[role=combobox]").Input("Kiwi"); // no match
        cut.Find("input[role=combobox]").TriggerEvent("onblur", new FocusEventArgs());

        // Reverts to the selected value's text (empty, since nothing is selected).
        Assert.Equal(string.Empty, cut.Find("input[role=combobox]").GetAttribute("value"));
        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void AllowCustomValue_WithConverter_CommitsTypedText()
    {
        using var ctx = CreateContext();
        string? selected = null;
        var cut = RenderCombobox(ctx, ps => ps
            .Add(c => c.AllowCustomValue, true)
            .Add(c => c.CustomValueConverter, text => text)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v)));

        cut.Find("input[role=combobox]").Input("Kiwi"); // no match
        cut.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal("Kiwi", selected);
        Assert.Equal("Kiwi", cut.Find("input[role=combobox]").GetAttribute("value"));
        Assert.Empty(cut.FindAll("[role=listbox]"));
    }

    [Fact]
    public void ItemsProvider_FiltersAsynchronously()
    {
        using var ctx = CreateContext();
        Func<string, ValueTask<IReadOnlyList<string>>> provider = text =>
            new ValueTask<IReadOnlyList<string>>(
                (IReadOnlyList<string>)Fruit.Where(f => f.Contains(text, StringComparison.OrdinalIgnoreCase)).ToArray());

        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.ItemsProvider, provider)
            .Add(c => c.DebounceMs, 10));

        cut.Find("input[role=combobox]").Input("Ap");

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll("[role=option]").Count));
    }

    [Fact]
    public void ItemsProvider_ShowsLoadingState_WithAriaBusy_WhileInFlight()
    {
        using var ctx = CreateContext();
        var tcs = new TaskCompletionSource<IReadOnlyList<string>>();
        Func<string, ValueTask<IReadOnlyList<string>>> provider = _ =>
            new ValueTask<IReadOnlyList<string>>(tcs.Task);

        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.ItemsProvider, provider)
            .Add(c => c.DebounceMs, 10));

        cut.Find("input[role=combobox]").Input("ap");

        // While the provider task is pending, the listbox is busy and shows the loading text.
        cut.WaitForAssertion(() => Assert.Equal("true", cut.Find("[role=listbox]").GetAttribute("aria-busy")));
        Assert.Contains("Loading", cut.Find(".blaze-combobox__status").TextContent, StringComparison.Ordinal);

        tcs.SetResult(new[] { "Apple" });

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[role=option]")));
        Assert.False(cut.Find("[role=listbox]").HasAttribute("aria-busy"));
    }

    [Fact]
    public void ItemsProvider_DebouncesRapidTyping_IntoASingleQuery()
    {
        using var ctx = CreateContext();
        var calls = 0;
        Func<string, ValueTask<IReadOnlyList<string>>> provider = _ =>
        {
            Interlocked.Increment(ref calls);
            return new ValueTask<IReadOnlyList<string>>((IReadOnlyList<string>)new[] { "Apple" });
        };

        var cut = ctx.Render<Combobox<string>>(ps => ps
            .Add(c => c.ItemsProvider, provider)
            .Add(c => c.DebounceMs, 60));

        var input = cut.Find("input[role=combobox]");
        input.Input("a");
        input.Input("ap");
        input.Input("app");

        // Only the final keystroke's query survives the debounce window.
        cut.WaitForAssertion(() => Assert.Equal(1, Volatile.Read(ref calls)));
    }

    // F4: one outside-click gesture fires both the JS outside-pointerdown commit
    // and the native blur commit; the value must be committed once, not twice.
    [Fact]
    public async Task OutsidePointerDown_ThenBlur_RaisesValueChanged_AtMostOnce()
    {
        using var ctx = CreateContext();
        var raised = 0;
        string? selected = null;
        var cut = RenderCombobox(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, v =>
            {
                raised++;
                selected = v;
            })));

        cut.Find("input[role=combobox]").Input("Apple"); // exact-text match

        // Both halves of a single outside click fire, in order.
        await ((IOutsideClickListener)cut.Instance).OnOutsidePointerDownAsync();
        cut.Find("input[role=combobox]").TriggerEvent("onblur", new FocusEventArgs());

        Assert.Equal("Apple", selected);
        Assert.Equal(1, raised);
    }

    // F4: committing an already-selected value (e.g. selecting an item then blurring)
    // is a no-op and must not re-raise ValueChanged.
    [Fact]
    public void SelectingItem_ThenBlur_DoesNotReRaiseValueChanged()
    {
        using var ctx = CreateContext();
        var raised = 0;
        var cut = RenderCombobox(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string?>(this, _ => raised++)));

        cut.Find("input[role=combobox]").Input("Ap");
        cut.FindAll("[role=option]")[0].Click(); // Apple
        Assert.Equal(1, raised);

        cut.Find("input[role=combobox]").TriggerEvent("onblur", new FocusEventArgs());
        Assert.Equal(1, raised);
    }

    // F5: the Escape that clears leftover text while the list is collapsed must not
    // bubble to an ancestor Dialog and close it.
    [Fact]
    public void EscapeClearingText_WhileCollapsed_DoesNotClose_AnAncestorDialog()
    {
        using var ctx = CreateContext();
        var host = ctx.Render<BlazeUI.Core.OverlayHost>();
        var dialogVisible = true;

        ctx.Render<Dialog>(ps => ps
            .Add(d => d.Visible, true)
            .Add(d => d.VisibleChanged, EventCallback.Factory.Create<bool>(this, v => dialogVisible = v))
            .Add(d => d.Title, "Filter")
            .AddChildContent<Combobox<string>>(cb => cb.Add(c => c.Items, Fruit)));

        var input = host.Find("input[role=combobox]");
        input.Input("App"); // opens the list, text present

        // First Escape closes the open list (handled, propagation stopped).
        host.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.True(dialogVisible);

        // Second Escape: list is collapsed but text remains, so the combobox clears
        // it and stops propagation - the ancestor Dialog must not see the Escape.
        host.Find("input[role=combobox]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Equal(string.Empty, host.Find("input[role=combobox]").GetAttribute("value"));
        Assert.True(dialogVisible);
        Assert.Single(host.FindAll(".blaze-dialog"));
    }
}
