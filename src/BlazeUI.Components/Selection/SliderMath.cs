using System.Globalization;

namespace BlazeUI.Components;

/// <summary>
/// Shared value math for <see cref="Slider"/> and <see cref="RangeSlider"/>:
/// snapping to the step, clamping to the range, and mapping a value to the 0..1
/// track fraction used for positioning. Kept separate so both sliders behave
/// identically.
/// </summary>
internal static class SliderMath
{
    /// <summary>Snaps <paramref name="value"/> to the nearest step and clamps it to [<paramref name="min"/>, <paramref name="max"/>].</summary>
    public static double SnapClamp(double value, double min, double max, double step)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }

        var clamped = Math.Clamp(value, min, max);
        if (step > 0)
        {
            var steps = Math.Round((clamped - min) / step, MidpointRounding.AwayFromZero);
            clamped = Math.Clamp(min + (steps * step), min, max);
        }

        // Guard against binary drift leaving values like 30.000000000000004.
        return Math.Round(clamped, 6);
    }

    /// <summary>The 0..1 position of <paramref name="value"/> within [<paramref name="min"/>, <paramref name="max"/>].</summary>
    public static double Fraction(double value, double min, double max)
    {
        // Normalize a reversed range (Min > Max) the same way SnapClamp does, so the
        // thumb positions consistently instead of pinning at 0.
        if (max < min)
        {
            (min, max) = (max, min);
        }

        var span = max - min;
        return span <= 0 ? 0 : Math.Clamp((value - min) / span, 0, 1);
    }

    /// <summary>Formats a 0..1 fraction as an invariant CSS percentage (trimmed to three decimals).</summary>
    public static string Percent(double fraction)
        => (fraction * 100).ToString("0.###", CultureInfo.InvariantCulture);
}
