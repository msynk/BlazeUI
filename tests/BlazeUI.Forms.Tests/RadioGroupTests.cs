using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the RadioGroup/Radio pair from BlazeUI.Components.
public sealed class RadioGroupTests
{
    private static RenderFragment Options(params string[] values) => builder =>
    {
        foreach (var value in values)
        {
            builder.OpenComponent<Radio<string>>(0);
            builder.AddComponentParameter(1, nameof(Radio<string>.Value), value);
            builder.AddComponentParameter(2, nameof(Radio<string>.ChildContent),
                (RenderFragment)(b => b.AddContent(0, value)));
            builder.CloseComponent();
        }
    };

    [Fact]
    public void RadioGroup_RendersRadiogroupRole_WithLabel()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Label, "Plan")
            .Add(g => g.ChildContent, Options("A", "B")));

        var group = cut.Find("[role=radiogroup]");
        Assert.Equal("Plan", group.GetAttribute("aria-label"));
    }

    [Fact]
    public void RadioGroup_SharesGeneratedName_AcrossRadios()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.ChildContent, Options("A", "B", "C")));

        var inputs = cut.FindAll("input[type=radio]");
        Assert.Equal(3, inputs.Count);

        var name = inputs[0].GetAttribute("name");
        Assert.False(string.IsNullOrEmpty(name));
        Assert.All(inputs, i => Assert.Equal(name, i.GetAttribute("name")));
    }

    [Fact]
    public void RadioGroup_ChecksRadioMatchingValue()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Value, "B")
            .Add(g => g.ChildContent, Options("A", "B")));

        var inputs = cut.FindAll("input[type=radio]");
        Assert.False(inputs[0].HasAttribute("checked"));
        Assert.True(inputs[1].HasAttribute("checked"));
    }

    [Fact]
    public void Radio_Change_UpdatesBoundValue()
    {
        using var ctx = new BunitContext();
        string? selected = null;

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v))
            .Add(g => g.ChildContent, Options("A", "B")));

        cut.FindAll("input[type=radio]")[1].Change(true);

        Assert.Equal("B", selected);
    }

    [Fact]
    public void RadioGroup_Disabled_DisablesEveryRadio()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Disabled, true)
            .Add(g => g.ChildContent, Options("A", "B")));

        Assert.Equal("true", cut.Find("[role=radiogroup]").GetAttribute("aria-disabled"));
        Assert.All(cut.FindAll("input[type=radio]"), i => Assert.True(i.HasAttribute("disabled")));
    }

    [Fact]
    public void Radio_IndividuallyDisabled_DoesNotSelect()
    {
        using var ctx = new BunitContext();
        string? selected = null;

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.ValueChanged, EventCallback.Factory.Create<string?>(this, v => selected = v))
            .Add(g => g.ChildContent, builder =>
            {
                builder.OpenComponent<Radio<string>>(0);
                builder.AddComponentParameter(1, nameof(Radio<string>.Value), "A");
                builder.AddComponentParameter(2, nameof(Radio<string>.Disabled), true);
                builder.CloseComponent();
            }));

        var input = cut.Find("input[type=radio]");
        Assert.True(input.HasAttribute("disabled"));

        input.Change(true);
        Assert.Null(selected);
    }

    [Fact]
    public void Radio_RendersLabelContent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.ChildContent, Options("Pro")));

        Assert.Equal("Pro", cut.Find(".blaze-radio__label").TextContent);
    }

    // Options with no ChildContent: every parameter on the Radio is an
    // immutable primitive, so without a mutable cascade the radio would skip
    // re-rendering when the group's value changes programmatically.
    private static RenderFragment LabellessOptions(params string[] values) => builder =>
    {
        foreach (var value in values)
        {
            builder.OpenComponent<Radio<string>>(0);
            builder.AddComponentParameter(1, nameof(Radio<string>.Value), value);
            builder.CloseComponent();
        }
    };

    [Fact]
    public void ProgrammaticValueChange_Updates_LabellessRadioCheckedState()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Value, "A")
            .Add(g => g.ChildContent, LabellessOptions("A", "B")));

        var inputs = cut.FindAll("input[type=radio]");
        Assert.True(inputs[0].HasAttribute("checked"));
        Assert.False(inputs[1].HasAttribute("checked"));

        cut.Render(ps => ps.Add(g => g.Value, "B"));

        inputs = cut.FindAll("input[type=radio]");
        Assert.False(inputs[0].HasAttribute("checked"));
        Assert.True(inputs[1].HasAttribute("checked"));
    }

    [Fact]
    public void RadioGroup_InsideFormField_PicksUp_IdDescribedByRequiredAndInvalid()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Plan")
            .Add(f => f.For, "plan")
            .Add(f => f.Error, "Pick a plan")
            .Add(f => f.Required, true)
            .AddChildContent<RadioGroup<string>>(g => g.Add(x => x.ChildContent, Options("A", "B"))));

        var group = cut.Find("[role=radiogroup]");
        Assert.Equal("plan", group.GetAttribute("id"));
        Assert.Equal("plan-error", group.GetAttribute("aria-describedby"));
        Assert.Equal("true", group.GetAttribute("aria-required"));
        Assert.Equal("true", group.GetAttribute("aria-invalid"));
    }

    [Fact]
    public void RadioGroup_InsideFormField_AssociatesLabelViaAriaLabelledby()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Plan")
            .Add(f => f.For, "plan")
            .AddChildContent<RadioGroup<string>>(g => g.Add(x => x.ChildContent, Options("A", "B"))));

        // The role=radiogroup div is not labelable, so <label for> cannot bind; it
        // associates with the field label through aria-labelledby -> the label's id.
        var group = cut.Find("[role=radiogroup]");
        var label = cut.Find("label.blaze-field__label");
        Assert.Equal("plan-label", label.GetAttribute("id"));
        Assert.Equal("plan-label", group.GetAttribute("aria-labelledby"));
    }

    [Fact]
    public void RadioGroup_ExplicitParameters_WinOverFormFieldContext()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Plan")
            .Add(f => f.For, "plan")
            .AddChildContent<RadioGroup<string>>(g => g
                .Add(x => x.Id, "custom-id")
                .Add(x => x.ChildContent, Options("A"))));

        Assert.Equal("custom-id", cut.Find("[role=radiogroup]").GetAttribute("id"));
    }

    [Fact]
    public void RadioGroup_RequiredAndInvalidParameters_RenderAriaAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<RadioGroup<string>>(ps => ps
            .Add(g => g.Required, true)
            .Add(g => g.Invalid, true)
            .Add(g => g.ChildContent, Options("A")));

        var group = cut.Find("[role=radiogroup]");
        Assert.Equal("true", group.GetAttribute("aria-required"));
        Assert.Equal("true", group.GetAttribute("aria-invalid"));
    }
}
