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
}
