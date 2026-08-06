namespace BlazeUI.Charts;

/// <summary>
/// A single named data series in a chart. Used by <see cref="BarChart"/>,
/// <see cref="LineChart"/> and <see cref="PieChart"/> for multi-series data.
/// </summary>
/// <param name="Name">The series name, shown in the legend and accessible table.</param>
/// <param name="Values">The series values, one per category, in order.</param>
/// <param name="Color">
/// An optional explicit color (any CSS color). When <c>null</c> the chart assigns
/// a color from the token-based palette (<c>--blaze-chart-1</c>…<c>--blaze-chart-8</c>).
/// </param>
public sealed record ChartSeries(string Name, IReadOnlyList<double> Values, string? Color = null);
