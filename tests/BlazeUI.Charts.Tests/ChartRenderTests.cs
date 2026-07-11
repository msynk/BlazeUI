using BlazeUI.Charts;
using Bunit;
using Xunit;

namespace BlazeUI.Charts.Tests;

public sealed class ChartRenderTests
{
    [Fact]
    public void BarChart_RendersOneBarPerValue_AsAccessibleImage()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<BarChart>(ps => ps
            .Add(c => c.Values, new double[] { 10, 20, 30 })
            .Add(c => c.Labels, new[] { "A", "B", "C" })
            .Add(c => c.Title, "Revenue"));

        var svg = cut.Find("svg");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal("Revenue", svg.GetAttribute("aria-label"));
        Assert.Equal(3, cut.FindAll("rect.blaze-chart__bar").Count);

        var texts = cut.FindAll("text").Select(t => t.TextContent).ToList();
        Assert.Contains("A", texts);
        Assert.Contains("B", texts);
        Assert.Contains("C", texts);
    }

    [Fact]
    public void BarChart_NoValues_RendersNoBars()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<BarChart>(ps => ps.Add(c => c.Values, Array.Empty<double>()));

        Assert.Empty(cut.FindAll("rect.blaze-chart__bar"));
        Assert.NotNull(cut.Find("svg"));
    }

    [Fact]
    public void LineChart_RendersLine_Area_AndOneDotPerPoint()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<LineChart>(ps => ps
            .Add(c => c.Values, new double[] { 1, 2, 3, 4 })
            .Add(c => c.Title, "Signups"));

        Assert.Single(cut.FindAll("polyline.blaze-chart__line"));
        Assert.Single(cut.FindAll("polygon.blaze-chart__area"));
        Assert.Equal(4, cut.FindAll("circle.blaze-chart__dot").Count);
        Assert.Equal("Signups", cut.Find("svg").GetAttribute("aria-label"));
    }
}
