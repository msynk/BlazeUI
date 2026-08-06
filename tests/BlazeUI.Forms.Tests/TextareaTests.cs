using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Textarea from BlazeUI.Components.
public sealed class TextareaTests
{
    [Fact]
    public void Textarea_RendersDefaults()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Textarea>();

        var textarea = cut.Find("textarea.blaze-textarea");
        Assert.Equal("3", textarea.GetAttribute("rows"));
        Assert.Contains("blaze-textarea--md", textarea.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Textarea_Input_UpdatesBoundValue()
    {
        using var ctx = new BunitContext();
        string? value = null;

        var cut = ctx.Render<Textarea>(ps => ps
            .Add(t => t.Value, value)
            .Add(t => t.ValueChanged, EventCallback.Factory.Create<string?>(this, v => value = v)));

        cut.Find("textarea").Input("hello\nworld");

        Assert.Equal("hello\nworld", value);
    }

    [Fact]
    public void Textarea_RendersValueAndPlaceholderAndRows()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Textarea>(ps => ps
            .Add(t => t.Value, "bio")
            .Add(t => t.Rows, 5)
            .Add(t => t.Placeholder, "About you"));

        var textarea = cut.Find("textarea");
        Assert.Equal("bio", textarea.GetAttribute("value"));
        Assert.Equal("5", textarea.GetAttribute("rows"));
        Assert.Equal("About you", textarea.GetAttribute("placeholder"));
    }

    [Fact]
    public void Textarea_DisabledAndReadOnly_RenderNativeAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Textarea>(ps => ps
            .Add(t => t.Disabled, true)
            .Add(t => t.ReadOnly, true));

        var textarea = cut.Find("textarea");
        Assert.True(textarea.HasAttribute("disabled"));
        Assert.True(textarea.HasAttribute("readonly"));
    }

    [Fact]
    public void Textarea_RequiredAndInvalid_RenderAriaState()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Textarea>(ps => ps
            .Add(t => t.Required, true)
            .Add(t => t.Invalid, true));

        var textarea = cut.Find("textarea");
        Assert.True(textarea.HasAttribute("required"));
        Assert.Equal("true", textarea.GetAttribute("aria-required"));
        Assert.Equal("true", textarea.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", textarea.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Textarea_InsideFormField_PicksUpIdAndDescribedBy()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Feedback")
            .Add(f => f.For, "feedback-1")
            .Add(f => f.Hint, "Be nice.")
            .AddChildContent<Textarea>());

        var textarea = cut.Find("textarea");
        Assert.Equal("feedback-1", textarea.GetAttribute("id"));
        Assert.Equal("feedback-1-hint", textarea.GetAttribute("aria-describedby"));
    }

    [Fact]
    public void Textarea_InsideFormFieldWithError_IsInvalidAndDescribedByError()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Feedback")
            .Add(f => f.For, "feedback-1")
            .Add(f => f.Error, "Too short.")
            .Add(f => f.Required, true)
            .AddChildContent<Textarea>());

        var textarea = cut.Find("textarea");
        Assert.Equal("true", textarea.GetAttribute("aria-invalid"));
        Assert.Equal("true", textarea.GetAttribute("aria-required"));
        Assert.Equal("feedback-1-error", textarea.GetAttribute("aria-describedby"));
    }

    [Theory]
    [InlineData(Size.Small, "blaze-textarea--sm")]
    [InlineData(Size.Large, "blaze-textarea--lg")]
    public void Textarea_AppliesSizeModifier(Size size, string expected)
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Textarea>(ps => ps.Add(t => t.Size, size));

        Assert.Contains(expected, cut.Find("textarea").GetAttribute("class"), StringComparison.Ordinal);
    }
}
