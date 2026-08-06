using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Checkbox and Select controls from BlazeUI.Components.
public sealed class SelectionRenderTests
{
    [Fact]
    public void Checkbox_ReflectsValue_AndTogglesOnChange()
    {
        using var ctx = new BunitContext();
        var value = false;

        var cut = ctx.Render<Checkbox>(ps => ps
            .Add(c => c.Value, value)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<bool>(this, v => value = v))
            .AddChildContent("Accept"));

        var input = cut.Find("input[type=checkbox]");
        Assert.False(input.HasAttribute("checked"));

        input.Change(true);
        Assert.True(value);
    }

    [Fact]
    public void Checkbox_Checked_RendersCheckedAttribute()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Value, true));

        Assert.True(cut.Find("input[type=checkbox]").HasAttribute("checked"));
    }

    [Fact]
    public void Checkbox_Indeterminate_SetsNativeIdlProperty_ViaJsModule()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Indeterminate, true));

        // The mixed state is the native `indeterminate` IDL property (set via
        // the core JS module), not an aria-checked attribute override.
        cut.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i =>
                i.Identifier == "setIndeterminate" && Equals(i.Arguments[1], true)));
        Assert.False(cut.Find("input[type=checkbox]").HasAttribute("aria-checked"));
    }

    [Fact]
    public void Checkbox_IndeterminateCleared_PushesFalseToIdlProperty()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Indeterminate, true));
        cut.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i =>
                i.Identifier == "setIndeterminate" && Equals(i.Arguments[1], true)));

        cut.Render(ps => ps.Add(c => c.Indeterminate, false));

        cut.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i =>
                i.Identifier == "setIndeterminate" && Equals(i.Arguments[1], false)));
    }

    [Fact]
    public void Checkbox_NotIndeterminate_MakesNoJsCall_AndHasNoMixedState()
    {
        using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Value, true));

        Assert.False(cut.Find("input[type=checkbox]").HasAttribute("aria-checked"));
        Assert.DoesNotContain(ctx.JSInterop.Invocations, i => i.Identifier == "setIndeterminate");
    }

    [Fact]
    public void Checkbox_Required_RendersRequiredAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Required, true));

        var input = cut.Find("input[type=checkbox]");
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
    }

    [Fact]
    public void Checkbox_Invalid_RendersInvalidState()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Checkbox>(ps => ps.Add(c => c.Invalid, true));

        Assert.Equal("true", cut.Find("input[type=checkbox]").GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", cut.Find("label.blaze-checkbox").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Select_Required_RendersRequiredAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "A" })
            .Add(s => s.Required, true));

        var select = cut.Find("select");
        Assert.True(select.HasAttribute("required"));
        Assert.Equal("true", select.GetAttribute("aria-required"));
    }

    [Fact]
    public void Select_RendersOptions_AndPlaceholder()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "A", "B", "C" })
            .Add(s => s.Placeholder, "Pick one"));

        var options = cut.FindAll("option");
        // placeholder + 3 items
        Assert.Equal(4, options.Count);
        Assert.Equal("Pick one", options[0].TextContent);
        Assert.Contains("blaze-select", cut.Find("select").GetAttribute("class"));
    }

    [Fact]
    public void Select_ChangingOption_UpdatesBoundValue()
    {
        using var ctx = new BunitContext();
        string? selected = null;

        var cut = ctx.Render<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "A", "B", "C" })
            .Add(s => s.Value, selected)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v)));

        // Options carry their index as value; choosing index 2 selects "C".
        cut.Find("select").Change("2");

        Assert.Equal("C", selected);
    }

    [Fact]
    public void Select_MarksSelectedOption_ForCurrentValue()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "A", "B", "C" })
            .Add(s => s.Value, "B"));

        var options = cut.FindAll("option");
        Assert.False(options[0].HasAttribute("selected"));
        Assert.True(options[1].HasAttribute("selected")); // "B"
    }
}
