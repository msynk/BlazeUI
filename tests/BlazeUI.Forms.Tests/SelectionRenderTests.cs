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
        using var ctx = new TestContext();
        var value = false;

        var cut = ctx.RenderComponent<Checkbox>(ps => ps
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
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Checkbox>(ps => ps.Add(c => c.Value, true));

        Assert.True(cut.Find("input[type=checkbox]").HasAttribute("checked"));
    }

    [Fact]
    public void Select_RendersOptions_AndPlaceholder()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Select<string>>(ps => ps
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
        using var ctx = new TestContext();
        string? selected = null;

        var cut = ctx.RenderComponent<Select<string>>(ps => ps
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
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Select<string>>(ps => ps
            .Add(s => s.Items, new[] { "A", "B", "C" })
            .Add(s => s.Value, "B"));

        var options = cut.FindAll("option");
        Assert.False(options[0].HasAttribute("selected"));
        Assert.True(options[1].HasAttribute("selected")); // "B"
    }
}
