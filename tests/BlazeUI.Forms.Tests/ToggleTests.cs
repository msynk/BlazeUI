using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the single Toggle button.
public sealed class ToggleTests
{
    [Fact]
    public void Toggle_RendersButton_WithAriaPressed()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Toggle>(ps => ps.AddChildContent("Bold"));

        var button = cut.Find("button.blaze-toggle");
        Assert.Equal("button", button.GetAttribute("type"));
        // Native <button> already exposes the button role implicitly; a redundant
        // explicit role="button" must not be emitted.
        Assert.Null(button.GetAttribute("role"));
        Assert.Equal("false", button.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void Toggle_Pressed_RendersAriaPressedTrue_AndClass()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Toggle>(ps => ps.Add(t => t.Pressed, true));

        var button = cut.Find("button");
        Assert.Equal("true", button.GetAttribute("aria-pressed"));
        Assert.Contains("is-pressed", button.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Toggle_Click_TogglesBoundState()
    {
        using var ctx = new BunitContext();
        var pressed = false;

        var cut = ctx.Render<Toggle>(ps => ps
            .Add(t => t.Pressed, pressed)
            .Add(t => t.PressedChanged, EventCallback.Factory.Create<bool>(this, v => pressed = v)));

        cut.Find("button").Click();
        Assert.True(pressed);
    }

    [Fact]
    public void Toggle_Disabled_DoesNotToggle()
    {
        using var ctx = new BunitContext();
        var changed = false;

        var cut = ctx.Render<Toggle>(ps => ps
            .Add(t => t.Disabled, true)
            .Add(t => t.PressedChanged, EventCallback.Factory.Create<bool>(this, _ => changed = true)));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));

        button.Click();
        Assert.False(changed);
    }
}
