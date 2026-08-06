using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// FormField cascades a FormFieldContext so Input/Select/Checkbox pick up their
// id, aria-describedby, required and invalid state automatically.
public sealed class FormFieldTests
{
    [Fact]
    public void Input_InsideField_GetsId_AndHintDescribedBy()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Email")
            .Add(f => f.For, "email")
            .Add(f => f.Hint, "We never share it.")
            .AddChildContent<Input>());

        var input = cut.Find("input");
        Assert.Equal("email", input.GetAttribute("id"));
        Assert.Equal("email-hint", input.GetAttribute("aria-describedby"));
        Assert.Equal("email", cut.Find("label").GetAttribute("for"));
        Assert.Equal("email-hint", cut.Find(".blaze-field__hint").GetAttribute("id"));
        Assert.False(input.HasAttribute("aria-invalid"));
    }

    [Fact]
    public void Input_InsideField_WithError_IsInvalid_AndDescribedByError()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Email")
            .Add(f => f.For, "email")
            .Add(f => f.Hint, "We never share it.")
            .Add(f => f.Error, "Required.")
            .AddChildContent<Input>());

        var input = cut.Find("input");
        Assert.Equal("email-error", input.GetAttribute("aria-describedby"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", input.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("email-error", cut.Find(".blaze-field__error").GetAttribute("id"));
        // The hint is replaced by the error, so no dangling hint reference.
        Assert.Empty(cut.FindAll(".blaze-field__hint"));
    }

    [Fact]
    public void Input_InsideRequiredField_IsRequired()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Email")
            .Add(f => f.For, "email")
            .Add(f => f.Required, true)
            .AddChildContent<Input>());

        var input = cut.Find("input");
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
    }

    [Fact]
    public void Input_ExplicitParameters_WinOverFieldContext()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.For, "email")
            .AddChildContent<Input>(i => i.Add(x => x.Id, "custom-id")));

        Assert.Equal("custom-id", cut.Find("input").GetAttribute("id"));
    }

    [Fact]
    public void Input_Standalone_HasNoFieldWiring()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Input>();

        var input = cut.Find("input");
        Assert.False(input.HasAttribute("id"));
        Assert.False(input.HasAttribute("aria-describedby"));
        Assert.False(input.HasAttribute("required"));
    }

    [Fact]
    public void Input_RequiredParameter_RendersRequiredAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Input>(ps => ps.Add(i => i.Required, true));

        var input = cut.Find("input");
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
    }

    [Fact]
    public void Select_InsideField_GetsId_DescribedBy_AndInvalidState()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Role")
            .Add(f => f.For, "role")
            .Add(f => f.Error, "Pick one.")
            .Add(f => f.Required, true)
            .AddChildContent<Select<string>>(s => s.Add(x => x.Items, new[] { "A", "B" })));

        var select = cut.Find("select");
        Assert.Equal("role", select.GetAttribute("id"));
        Assert.Equal("role-error", select.GetAttribute("aria-describedby"));
        Assert.Equal("true", select.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", select.GetAttribute("class"), StringComparison.Ordinal);
        Assert.True(select.HasAttribute("required"));
        Assert.Equal("true", select.GetAttribute("aria-required"));
    }

    [Fact]
    public void Checkbox_InsideField_GetsId_DescribedBy_AndInvalidState()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Terms")
            .Add(f => f.For, "terms")
            .Add(f => f.Hint, "Please read them.")
            .Add(f => f.Required, true)
            .AddChildContent<Checkbox>(c => c.AddChildContent("I agree")));

        var input = cut.Find("input[type=checkbox]");
        Assert.Equal("terms", input.GetAttribute("id"));
        Assert.Equal("terms-hint", input.GetAttribute("aria-describedby"));
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
    }
}
