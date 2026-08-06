using BlazeUI.Charts;
using Xunit;

namespace BlazeUI.Charts.Tests;

public sealed class ChartScaleTests
{
    [Fact]
    public void MapValue_IsLinear()
    {
        Assert.Equal(50, ChartScale.MapValue(5, 0, 10, 0, 100));
        Assert.Equal(0, ChartScale.MapValue(0, 0, 10, 0, 100));
        Assert.Equal(100, ChartScale.MapValue(10, 0, 10, 0, 100));
    }

    [Fact]
    public void MapValue_SupportsInvertedRange_ForYAxis()
    {
        // Larger values map to smaller y (upward) when range is bottom..top.
        Assert.Equal(200, ChartScale.MapValue(0, 0, 10, 200, 0));
        Assert.Equal(0, ChartScale.MapValue(10, 0, 10, 200, 0));
    }

    [Fact]
    public void MapValue_DegenerateDomain_ReturnsRangeStart()
        => Assert.Equal(50, ChartScale.MapValue(5, 5, 5, 50, 100));

    [Fact]
    public void Ticks_ProducesEvenlySpacedNiceValues()
    {
        var ticks = ChartScale.Ticks(0, 10, 5);

        Assert.Equal(new double[] { 0, 2, 4, 6, 8, 10 }, ticks);
    }

    [Fact]
    public void Ticks_SpanTheDataRange_Ascending()
    {
        var ticks = ChartScale.Ticks(3, 97, 4);

        Assert.True(ticks[0] <= 3);
        Assert.True(ticks[^1] >= 97);
        for (var i = 1; i < ticks.Count; i++)
        {
            Assert.True(ticks[i] > ticks[i - 1]);
        }
    }

    [Fact]
    public void Ticks_DegenerateRange_ReturnsSingle()
        => Assert.Equal(new double[] { 7 }, ChartScale.Ticks(7, 7, 4));

    [Fact]
    public void Extent_SpansMinAndMaxAcrossAllSeries()
    {
        var series = new List<ChartSeries>
        {
            new("A", new double[] { 3, 8, 5 }),
            new("B", new double[] { -2, 12, 4 }),
        };

        var (min, max) = ChartData.Extent(series);

        Assert.Equal(-2, min);
        Assert.Equal(12, max);
    }

    [Fact]
    public void Extent_NoData_ReturnsZeroZero()
        => Assert.Equal((0d, 0d), ChartData.Extent([]));

    [Fact]
    public void StackedTotals_SumsPerCategoryAcrossSeries()
    {
        var series = new List<ChartSeries>
        {
            new("A", new double[] { 1, 2, 3 }),
            new("B", new double[] { 10, 20 }),
        };

        Assert.Equal(new double[] { 11, 22, 3 }, ChartData.StackedTotals(series));
    }

    [Fact]
    public void Resolve_SingleValues_BecomesOneUnnamedSeries()
    {
        var resolved = ChartData.Resolve(new double[] { 1, 2, 3 }, null);

        Assert.Single(resolved);
        Assert.Equal(string.Empty, resolved[0].Name);
        Assert.Equal(new double[] { 1, 2, 3 }, resolved[0].Values);
    }

    [Fact]
    public void Resolve_BothValuesAndSeries_Throws()
    {
        var series = new List<ChartSeries> { new("A", new double[] { 1 }) };

        Assert.Throws<InvalidOperationException>(
            () => ChartData.Resolve(new double[] { 1, 2 }, series));
    }
}
