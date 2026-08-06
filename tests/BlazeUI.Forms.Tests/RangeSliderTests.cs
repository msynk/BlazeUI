using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render/keyboard tests for the two-thumb RangeSlider.
public sealed class RangeSliderTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    [Fact]
    public void RangeSlider_RendersTwoThumbs_WithCrossConstrainedRanges()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, 20)
            .Add(s => s.HighValue, 70)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.AriaLabel, "Price"));

        var thumbs = cut.FindAll("[role=slider]");
        Assert.Equal(2, thumbs.Count);

        // Low thumb: min=Min, max=HighValue.
        Assert.Equal("0", thumbs[0].GetAttribute("aria-valuemin"));
        Assert.Equal("70", thumbs[0].GetAttribute("aria-valuemax"));
        Assert.Equal("20", thumbs[0].GetAttribute("aria-valuenow"));
        Assert.Equal("Price minimum", thumbs[0].GetAttribute("aria-label"));

        // High thumb: min=LowValue, max=Max.
        Assert.Equal("20", thumbs[1].GetAttribute("aria-valuemin"));
        Assert.Equal("100", thumbs[1].GetAttribute("aria-valuemax"));
        Assert.Equal("70", thumbs[1].GetAttribute("aria-valuenow"));
        Assert.Equal("Price maximum", thumbs[1].GetAttribute("aria-label"));
    }

    [Fact]
    public void RangeSlider_LowThumb_CannotCrossAboveHigh()
    {
        using var ctx = CreateContext();
        double low = 60;
        var high = 70;

        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, low)
            .Add(s => s.HighValue, high)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, 20)
            .Add(s => s.LowValueChanged, EventCallback.Factory.Create<double>(this, v => low = v)));

        // ArrowRight would push low to 80, but it is clamped to the current high (70).
        cut.FindAll("[role=slider]")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.True(low <= high);
        Assert.Equal(70, low);
    }

    [Fact]
    public void RangeSlider_HighThumb_ArrowRight_Increases()
    {
        using var ctx = CreateContext();
        double high = 70;

        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, 20)
            .Add(s => s.HighValue, high)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, 5)
            .Add(s => s.HighValueChanged, EventCallback.Factory.Create<double>(this, v => high = v)));

        cut.FindAll("[role=slider]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal(75, high);
    }

    [Fact]
    public void RangeSlider_LowValueAboveHighValue_RendersNonNegativeWidth()
    {
        using var ctx = CreateContext();

        // Degenerate input: LowValue > HighValue. The band width must not be negative.
        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, 70)
            .Add(s => s.HighValue, 20)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100));

        var band = cut.Find(".blaze-slider__range").GetAttribute("style");
        Assert.NotNull(band);
        Assert.DoesNotContain("width:-", band, StringComparison.Ordinal);
        // |70% - 20%| = 50% band.
        Assert.Contains("width:50%", band, StringComparison.Ordinal);
    }

    [Fact]
    public void RangeSlider_ReversedMinMax_ThumbFractionIsNotPinnedToZero()
    {
        using var ctx = CreateContext();

        // Min > Max is normalized by SliderMath.Fraction so the thumb positions
        // instead of pinning at inset-inline-start:0%.
        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, 25)
            .Add(s => s.HighValue, 75)
            .Add(s => s.Min, 100)
            .Add(s => s.Max, 0));

        var lowThumb = cut.FindAll("[role=slider]")[0];
        var style = lowThumb.GetAttribute("style");
        Assert.NotNull(style);
        Assert.DoesNotContain("inset-inline-start:0%", style, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void RangeSlider_NonPositiveStep_ArrowRight_StillIncreases(double step)
    {
        using var ctx = CreateContext();
        double high = 50;

        var cut = ctx.Render<RangeSlider>(ps => ps
            .Add(s => s.LowValue, 20)
            .Add(s => s.HighValue, high)
            .Add(s => s.Min, 0)
            .Add(s => s.Max, 100)
            .Add(s => s.Step, step)
            .Add(s => s.HighValueChanged, EventCallback.Factory.Create<double>(this, v => high = v)));

        cut.FindAll("[role=slider]")[1].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        // Effective step is positive, so ArrowRight increases the value.
        Assert.True(high > 50, $"expected high > 50 but was {high}");
    }

    [Fact]
    public void RangeSlider_Disabled_ThumbsNotFocusable()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<RangeSlider>(ps => ps.Add(s => s.Disabled, true));

        Assert.All(cut.FindAll("[role=slider]"), t => Assert.Equal("-1", t.GetAttribute("tabindex")));
    }
}
