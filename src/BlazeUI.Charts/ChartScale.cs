namespace BlazeUI.Charts;

/// <summary>
/// Pure charting math: mapping data values to pixel coordinates and generating
/// "nice" axis ticks. Kept separate so it is unit-testable without rendering.
/// </summary>
public static class ChartScale
{
    /// <summary>
    /// Linearly maps <paramref name="value"/> from the data domain
    /// [<paramref name="domainMin"/>, <paramref name="domainMax"/>] to the pixel
    /// range [<paramref name="rangeStart"/>, <paramref name="rangeEnd"/>].
    /// For a Y axis, pass <paramref name="rangeStart"/> as the bottom pixel and
    /// <paramref name="rangeEnd"/> as the top (so larger values map upward).
    /// </summary>
    public static double MapValue(double value, double domainMin, double domainMax, double rangeStart, double rangeEnd)
    {
        if (domainMax <= domainMin)
        {
            return rangeStart;
        }

        var t = (value - domainMin) / (domainMax - domainMin);
        return rangeStart + (t * (rangeEnd - rangeStart));
    }

    /// <summary>
    /// Produces evenly-spaced, human-friendly tick values that span
    /// [<paramref name="min"/>, <paramref name="max"/>], targeting roughly
    /// <paramref name="desiredCount"/> intervals (1, 2, 5 × 10ⁿ steps).
    /// </summary>
    public static IReadOnlyList<double> Ticks(double min, double max, int desiredCount)
    {
        if (desiredCount < 1)
        {
            desiredCount = 1;
        }

        if (max <= min)
        {
            return [min];
        }

        var rawStep = (max - min) / desiredCount;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(rawStep)));
        var normalized = rawStep / magnitude;
        var niceMultiplier = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        var step = niceMultiplier * magnitude;

        var niceMin = Math.Floor(min / step) * step;
        var niceMax = Math.Ceiling(max / step) * step;

        var ticks = new List<double>();
        for (var value = niceMin; value <= niceMax + (step * 0.5); value += step)
        {
            ticks.Add(Math.Round(value, 10));
        }

        return ticks;
    }
}
