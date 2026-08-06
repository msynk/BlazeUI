namespace BlazeUI.Charts;

/// <summary>
/// Shared helpers for resolving chart inputs. Charts accept either a single
/// <c>Values</c> list (backward-compatible) or a multi-series <c>Series</c> list;
/// this normalizes them into one representation and computes the combined value
/// range across all series.
/// </summary>
public static class ChartData
{
    /// <summary>
    /// Normalizes the two input shapes into a single list of series.
    /// Exactly one of <paramref name="values"/> / <paramref name="series"/> may be
    /// supplied: a non-empty <paramref name="values"/> becomes one unnamed series;
    /// <paramref name="series"/> is used as-is. Supplying both throws.
    /// </summary>
    /// <exception cref="InvalidOperationException">Both <paramref name="values"/> and <paramref name="series"/> are set.</exception>
    public static IReadOnlyList<ChartSeries> Resolve(
        IReadOnlyList<double>? values,
        IReadOnlyList<ChartSeries>? series)
    {
        var hasValues = values is { Count: > 0 };
        var hasSeries = series is { Count: > 0 };

        if (hasValues && hasSeries)
        {
            throw new InvalidOperationException(
                "Set either Values (single series) or Series (multi-series), not both.");
        }

        if (hasSeries)
        {
            return series!;
        }

        if (hasValues)
        {
            return [new ChartSeries(string.Empty, values!)];
        }

        return [];
    }

    /// <summary>
    /// The combined [min, max] across every value in every series. Returns
    /// <c>(0, 0)</c> when there is no data.
    /// </summary>
    public static (double Min, double Max) Extent(IReadOnlyList<ChartSeries> series)
    {
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        foreach (var s in series)
        {
            foreach (var v in s.Values)
            {
                if (v < min)
                {
                    min = v;
                }

                if (v > max)
                {
                    max = v;
                }
            }
        }

        return double.IsInfinity(min) ? (0, 0) : (min, max);
    }

    /// <summary>
    /// The per-category sums across all series (used for stacked bars). The result
    /// length is the longest series; missing values count as zero.
    /// </summary>
    public static IReadOnlyList<double> StackedTotals(IReadOnlyList<ChartSeries> series)
    {
        var length = 0;
        foreach (var s in series)
        {
            if (s.Values.Count > length)
            {
                length = s.Values.Count;
            }
        }

        var totals = new double[length];
        foreach (var s in series)
        {
            for (var i = 0; i < s.Values.Count; i++)
            {
                totals[i] += s.Values[i];
            }
        }

        return totals;
    }
}
