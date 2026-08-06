using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Switch toggle from BlazeUI.Components.
public sealed class SwitchTests
{
    [Fact]
    public void Switch_RendersButtonWithSwitchRole()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Switch>(ps => ps.AddChildContent("Notifications"));

        var button = cut.Find("button.blaze-switch");
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("switch", button.GetAttribute("role"));
        Assert.Equal("false", button.GetAttribute("aria-checked"));
    }

    [Fact]
    public void Switch_On_RendersAriaCheckedTrue()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Switch>(ps => ps.Add(s => s.Value, true));

        Assert.Equal("true", cut.Find("button").GetAttribute("aria-checked"));
    }

    [Fact]
    public void Switch_Click_TogglesBoundValue()
    {
        using var ctx = new BunitContext();
        var value = false;

        var cut = ctx.Render<Switch>(ps => ps
            .Add(s => s.Value, value)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<bool>(this, v => value = v)));

        cut.Find("button").Click();
        Assert.True(value);
    }

    [Fact]
    public void Switch_ClickWhenOn_TogglesOff()
    {
        using var ctx = new BunitContext();
        var value = true;

        var cut = ctx.Render<Switch>(ps => ps
            .Add(s => s.Value, value)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<bool>(this, v => value = v)));

        cut.Find("button").Click();
        Assert.False(value);
    }

    [Fact]
    public void Switch_Disabled_RendersDisabled_AndDoesNotToggle()
    {
        using var ctx = new BunitContext();
        var changed = false;

        var cut = ctx.Render<Switch>(ps => ps
            .Add(s => s.Disabled, true)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<bool>(this, _ => changed = true)));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Contains("is-disabled", button.GetAttribute("class"), StringComparison.Ordinal);

        button.Click();
        Assert.False(changed);
    }

    [Fact]
    public void Switch_Required_RendersAriaRequired()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Switch>(ps => ps.Add(s => s.Required, true));

        Assert.Equal("true", cut.Find("button").GetAttribute("aria-required"));
    }

    [Fact]
    public void Switch_Invalid_RendersAriaInvalid_AndInvalidClass()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Switch>(ps => ps.Add(s => s.Invalid, true));

        var button = cut.Find("button");
        Assert.Equal("true", button.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", button.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Switch_InsideFormField_PicksUp_IdDescribedByRequiredAndInvalid()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Notifications")
            .Add(f => f.For, "notify")
            .Add(f => f.Error, "Turn it on")
            .Add(f => f.Required, true)
            .AddChildContent<Switch>(s => s.AddChildContent("Notify me")));

        var button = cut.Find("button.blaze-switch");
        Assert.Equal("notify", button.GetAttribute("id"));
        Assert.Equal("notify-error", button.GetAttribute("aria-describedby"));
        Assert.Equal("true", button.GetAttribute("aria-required"));
        Assert.Equal("true", button.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", button.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Switch_ExplicitId_WinsOverFormFieldContext()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Notifications")
            .Add(f => f.For, "notify")
            .AddChildContent<Switch>(s => s.Add(x => x.Id, "custom-id")));

        Assert.Equal("custom-id", cut.Find("button.blaze-switch").GetAttribute("id"));
    }

    [Fact]
    public void Switch_RendersLabel_AndTrackIsDecorative()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Switch>(ps => ps.AddChildContent("Dark mode"));

        Assert.Equal("Dark mode", cut.Find(".blaze-switch__label").TextContent);
        Assert.Equal("true", cut.Find(".blaze-switch__track").GetAttribute("aria-hidden"));
    }
}
