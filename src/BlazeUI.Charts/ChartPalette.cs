namespace BlazeUI.Charts;

/// <summary>
/// Resolves per-series visual encodings that are shared by every chart type:
/// a token-based color palette and a set of distinct stroke-dash patterns used
/// as a non-color differentiator for accessibility.
/// </summary>
public static class ChartPalette
{
    /// <summary>The number of distinct palette color tokens (<c>--blaze-chart-1</c>…<c>--blaze-chart-8</c>).</summary>
    public const int ColorCount = 8;

    // Stroke-dash patterns cycled when UsePatterns is on. The first is solid so a
    // single-series chart looks unchanged; the rest are visually distinct.
    private static readonly string[] DashPatterns =
    [
        "none",
        "6 4",
        "1 5",
        "10 4 2 4",
        "3 3",
        "12 5",
        "8 3 2 3 2 3",
        "2 6",
    ];

    /// <summary>
    /// The palette color for the series at <paramref name="index"/>. Wraps a CSS
    /// custom property so it follows the active theme; the index cycles through
    /// the eight palette tokens.
    /// </summary>
    public static string Color(int index)
        => $"var(--blaze-chart-{(Wrap(index, ColorCount) + 1)})";

    /// <summary>
    /// The explicit series color when provided, otherwise the palette color for
    /// <paramref name="index"/>.
    /// </summary>
    public static string ColorFor(ChartSeries series, int index)
        => string.IsNullOrWhiteSpace(series.Color) ? Color(index) : series.Color!;

    /// <summary>
    /// The stroke-dash pattern for the series at <paramref name="index"/>, or
    /// <c>null</c> for a solid stroke (the first slot / when patterns are off).
    /// </summary>
    public static string? DashPattern(int index)
    {
        var pattern = DashPatterns[Wrap(index, DashPatterns.Length)];
        return pattern == "none" ? null : pattern;
    }

    private static int Wrap(int index, int count)
    {
        var mod = index % count;
        return mod < 0 ? mod + count : mod;
    }
}
