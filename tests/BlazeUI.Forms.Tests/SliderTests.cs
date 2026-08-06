using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render/keyboard tests for the single-thumb Slider.
public sealed class SliderTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose; // pointer/focus interop is a no-op in tests
        return ctx;
    }

    [Fact]
    public void Slider_RendersThumbWithSliderRoleAndAria()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, 30)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.AriaLabel, "Volume"));

        var thumb = cut.Find("[role=slider]");
        Assert.Equal("0", thumb.GetAttribute("aria-valuemin"));
        Assert.Equal("100", thumb.GetAttribute("aria-valuemax"));
        Assert.Equal("30", thumb.GetAttribute("aria-valuenow"));
        Assert.Equal("horizontal", thumb.GetAttribute("aria-orientation"));
        Assert.Equal("Volume", thumb.GetAttribute("aria-label"));
        Assert.Equal("0", thumb.GetAttribute("tabindex"));
    }

    [Fact]
    public void Slider_Vertical_SetsAriaOrientation()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<Slider>(ps => ps.Add(s => s.Orientation, Orientation.Vertical));

        Assert.Equal("vertical", cut.Find("[role=slider]").GetAttribute("aria-orientation"));
    }

    [Theory]
    [InlineData("ArrowRight", 35)]
    [InlineData("ArrowUp", 35)]
    [InlineData("ArrowLeft", 25)]
    [InlineData("ArrowDown", 25)]
    [InlineData("Home", 0)]
    [InlineData("End", 100)]
    [InlineData("PageUp", 80)]     // 30 + (5*10) = 80
    [InlineData("PageDown", 0)]    // 30 - (5*10) = -20, clamped to Min
    public void Slider_Keyboard_AdjustsValue(string key, int expected)
    {
        using var ctx = CreateContext();
        double value = 30;

        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, value)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, 5)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<double>(this, v => value = v)));

        cut.Find("[role=slider]").KeyDown(new KeyboardEventArgs { Key = key });

        Assert.Equal(expected, value);
    }

    [Fact]
    public void Slider_SnapsToStep()
    {
        using var ctx = CreateContext();
        double value = 30;

        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, value)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, 10)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<double>(this, v => value = v)));

        cut.Find("[role=slider]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal(40, value);
    }

    [Fact]
    public void Slider_Disabled_DoesNotChange_AndIsNotFocusable()
    {
        using var ctx = CreateContext();
        var changed = false;

        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, 30)
            .Add(s => s.Disabled, true)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<double>(this, _ => changed = true)));

        var thumb = cut.Find("[role=slider]");
        Assert.Equal("-1", thumb.GetAttribute("tabindex"));
        Assert.Equal("true", thumb.GetAttribute("aria-disabled"));

        thumb.KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.False(changed);
    }

    [Fact]
    public void Slider_PointerDown_HandsTrackElementToJsHelper_AndAppliesFraction()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        // The pointer->fraction math (including RTL inversion) lives in the JS
        // helper; this asserts the component hands it the track element and pointer
        // coords and applies the returned fraction. RTL math itself is verified in JS.
        module.Setup<double>("sliderValueFromPointer", _ => true).SetResult(0.5);

        double value = 0;
        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, value)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, 1)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<double>(this, v => value = v)));

        cut.Find(".blaze-slider__track")
            .TriggerEvent("onpointerdown", new PointerEventArgs { ClientX = 10, ClientY = 0 });

        module.VerifyInvoke("sliderValueFromPointer");
        var invocation = module.Invocations["sliderValueFromPointer"].Single();
        // First argument is the track element reference the helper measures against.
        Assert.IsType<ElementReference>(invocation.Arguments[0]);
        // fraction 0.5 -> 0 + 0.5 * (100 - 0) = 50.
        Assert.Equal(50, value);
    }

    [Fact]
    public void Slider_ValueFormat_DrivesAriaValueText()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<Slider>(ps => ps
            .Add(s => s.Value, 40)
            .Add(s => s.ValueFormat, v => $"{v}%"));

        Assert.Equal("40%", cut.Find("[role=slider]").GetAttribute("aria-valuetext"));
    }

    [Fact]
    public void Slider_InsideFormField_PicksUpIdDescribedByRequiredInvalid()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Volume")
            .Add(f => f.For, "vol")
            .Add(f => f.Error, "Too loud")
            .Add(f => f.Required, true)
            .AddChildContent<Slider>(s => s.Add(x => x.AriaLabel, "Volume")));

        var thumb = cut.Find("[role=slider]");
        Assert.Equal("vol", thumb.GetAttribute("id"));
        Assert.Equal("vol-error", thumb.GetAttribute("aria-describedby"));
        Assert.Equal("true", thumb.GetAttribute("aria-required"));
        Assert.Equal("true", thumb.GetAttribute("aria-invalid"));
        Assert.Contains("is-invalid", cut.Find(".blaze-slider").GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Slider_InsideFormField_AssociatesLabelViaAriaLabelledby()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Volume")
            .Add(f => f.For, "vol")
            .AddChildContent<Slider>(s => { }));

        // The role=slider thumb is not labelable, so it associates with the field
        // label via aria-labelledby -> the label's id.
        var thumb = cut.Find("[role=slider]");
        var label = cut.Find("label.blaze-field__label");
        Assert.Equal("vol-label", label.GetAttribute("id"));
        Assert.Equal("vol-label", thumb.GetAttribute("aria-labelledby"));
    }
}
