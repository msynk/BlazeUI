using BlazeUI.Charts;
using Bunit;
using Xunit;

namespace BlazeUI.Charts.Tests;

public sealed class ChartRenderTests
{
    [Fact]
    public void BarChart_RendersOneBarPerValue_AsAccessibleImage()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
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
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps.Add(c => c.Values, Array.Empty<double>()));

        Assert.Empty(cut.FindAll("rect.blaze-chart__bar"));
        Assert.NotNull(cut.Find("svg"));
    }

    [Fact]
    public void LineChart_RendersLine_Area_AndOneDotPerPoint()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<LineChart>(ps => ps
            .Add(c => c.Values, new double[] { 1, 2, 3, 4 })
            .Add(c => c.Title, "Signups"));

        Assert.Single(cut.FindAll("polyline.blaze-chart__line"));
        Assert.Single(cut.FindAll("polygon.blaze-chart__area"));
        Assert.Equal(4, cut.FindAll("circle.blaze-chart__dot").Count);
        Assert.Equal("Signups", cut.Find("svg").GetAttribute("aria-label"));
    }

    private static IReadOnlyList<ChartSeries> TwoSeries() =>
    [
        new("Revenue", new double[] { 10, 20, 30 }),
        new("Cost", new double[] { 5, 8, 12 }),
    ];

    [Fact]
    public void LineChart_MultiSeries_RendersOnePolylinePerSeries_WithLegend()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<LineChart>(ps => ps
            .Add(c => c.Series, TwoSeries())
            .Add(c => c.Labels, new[] { "A", "B", "C" }));

        // One polyline per series; no area fill in multi-series mode.
        Assert.Equal(2, cut.FindAll("polyline.blaze-chart__line").Count);
        Assert.Empty(cut.FindAll("polygon.blaze-chart__area"));

        var legend = cut.Find("ul.blaze-chart__legend");
        var names = legend.QuerySelectorAll("li").Select(li => li.TextContent.Trim()).ToList();
        Assert.Contains("Revenue", names);
        Assert.Contains("Cost", names);
    }

    [Fact]
    public void LineChart_UsePatterns_SetsDashArrayOnLaterSeries()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<LineChart>(ps => ps
            .Add(c => c.Series, TwoSeries())
            .Add(c => c.UsePatterns, true));

        var dashed = cut.FindAll("polyline.blaze-chart__line")
            .Any(p => !string.IsNullOrEmpty(p.GetAttribute("stroke-dasharray")));
        Assert.True(dashed);
    }

    [Fact]
    public void BarChart_MultiSeries_GroupedHasOneBarPerSeriesPerCategory()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Series, TwoSeries())
            .Add(c => c.Labels, new[] { "A", "B", "C" }));

        var bars = cut.FindAll("rect.blaze-chart__bar");
        Assert.Equal(6, bars.Count);

        // Grouped: every bar sits at its own x (2 series × 3 categories).
        var distinctX = bars.Select(b => b.GetAttribute("x")).Distinct().Count();
        Assert.Equal(6, distinctX);
    }

    [Fact]
    public void BarChart_Stacked_SharesCategoryXAcrossSeries()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Series, TwoSeries())
            .Add(c => c.Stacked, true)
            .Add(c => c.Labels, new[] { "A", "B", "C" }));

        var bars = cut.FindAll("rect.blaze-chart__bar");
        Assert.Equal(6, bars.Count);

        // Stacked: the two series share one x per category (3 categories).
        var distinctX = bars.Select(b => b.GetAttribute("x")).Distinct().Count();
        Assert.Equal(3, distinctX);
    }

    [Fact]
    public void BarChart_AxisTitles_AreRenderedAsText()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Values, new double[] { 1, 2, 3 })
            .Add(c => c.XAxisTitle, "Months")
            .Add(c => c.YAxisTitle, "Revenue"));

        var texts = cut.FindAll("text").Select(t => t.TextContent).ToList();
        Assert.Contains("Months", texts);
        Assert.Contains("Revenue", texts);
    }

    [Fact]
    public void BarChart_AccessibleTable_IsRenderedWithCaptionAndRows()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Series, TwoSeries())
            .Add(c => c.Labels, new[] { "A", "B", "C" })
            .Add(c => c.Title, "Budget"));

        var table = cut.Find("div.blaze-sr-only table");
        Assert.Equal("Budget", table.QuerySelector("caption")!.TextContent);
        // One data row per category.
        Assert.Equal(3, table.QuerySelectorAll("tbody tr").Count);
    }

    [Fact]
    public void BarChart_ValuesAndSeriesTogether_Throws()
    {
        using var ctx = new BunitContext();

        Assert.ThrowsAny<InvalidOperationException>(() =>
            ctx.Render<BarChart>(ps => ps
                .Add(c => c.Values, new double[] { 1, 2 })
                .Add(c => c.Series, TwoSeries())));
    }

    [Fact]
    public void PieChart_RendersOneSlicePerCategory_AsAccessibleImage()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<PieChart>(ps => ps
            .Add(c => c.Values, new double[] { 30, 50, 20 })
            .Add(c => c.Labels, new[] { "A", "B", "C" })
            .Add(c => c.Title, "Share"));

        var svg = cut.Find("svg");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal(3, cut.FindAll("path.blaze-chart__slice").Count);

        // The desc summarizes the data: total plus each slice's percentage.
        var desc = cut.Find("desc").TextContent;
        Assert.Contains("Total 100", desc);
        Assert.Contains("50%", desc);
    }

    [Fact]
    public void PieChart_ShowPercentages_RendersPercentLabels()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<PieChart>(ps => ps
            .Add(c => c.Values, new double[] { 25, 75 })
            .Add(c => c.ShowPercentages, true));

        var texts = cut.FindAll("text").Select(t => t.TextContent).ToList();
        Assert.Contains("25%", texts);
        Assert.Contains("75%", texts);
    }

    [Fact]
    public void PieChart_SingleSlice_RendersFullCircle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<PieChart>(ps => ps
            .Add(c => c.Values, new double[] { 42 })
            .Add(c => c.Labels, new[] { "Only" }));

        Assert.Single(cut.FindAll("circle.blaze-chart__slice"));
        Assert.Empty(cut.FindAll("path.blaze-chart__slice"));
    }

    [Fact]
    public void PieChart_AccessibleTable_ListsSlicesWithPercentages()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<PieChart>(ps => ps
            .Add(c => c.Values, new double[] { 30, 50, 20 })
            .Add(c => c.Labels, new[] { "A", "B", "C" }));

        var table = cut.Find("div.blaze-sr-only table");
        Assert.Equal(3, table.QuerySelectorAll("tbody tr").Count);
    }

    // F1: a single series with a negative value must render a visible bar that
    // grows downward from the zero baseline instead of collapsing to zero height.
    [Fact]
    public void BarChart_SingleSeriesWithNegative_RendersBarBelowBaseline()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Values, new double[] { 20, -10 }));

        var bars = cut.FindAll("rect.blaze-chart__bar");
        Assert.Equal(2, bars.Count);

        int Y(int i) => int.Parse(bars[i].GetAttribute("y")!, System.Globalization.CultureInfo.InvariantCulture);
        int H(int i) => int.Parse(bars[i].GetAttribute("height")!, System.Globalization.CultureInfo.InvariantCulture);

        // The positive bar's bottom edge sits on the zero line.
        var zeroY = Y(0) + H(0);

        // The negative bar starts at the zero line, is visible, and extends below it.
        Assert.Equal(zeroY, Y(1));
        Assert.True(H(1) > 0, "negative bar must have a visible height");
        Assert.True(Y(1) + H(1) > zeroY, "negative bar must extend below the zero baseline");
    }

    // F1: all-positive data keeps the original look - bars grow up from the plot
    // bottom (the domain min stays 0), so every bar's baseline is the same.
    [Fact]
    public void BarChart_AllPositive_KeepsZeroBaselineAtPlotBottom()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Values, new double[] { 10, 20, 30 }));

        var bars = cut.FindAll("rect.blaze-chart__bar");
        int Baseline(int i) =>
            int.Parse(bars[i].GetAttribute("y")!, System.Globalization.CultureInfo.InvariantCulture)
            + int.Parse(bars[i].GetAttribute("height")!, System.Globalization.CultureInfo.InvariantCulture);

        var baseline = Baseline(0);
        Assert.Equal(baseline, Baseline(1));
        Assert.Equal(baseline, Baseline(2));
    }

    // F1: a stacked chart whose category totals are all negative must not collapse
    // the axis - the domain has to extend into the negatives and the bars stay visible.
    [Fact]
    public void BarChart_StackedNetNegative_DoesNotCollapseAxis()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Series, (IReadOnlyList<ChartSeries>)
            [
                new("A", new double[] { -10, -20 }),
                new("B", new double[] { -5, -5 }),
            ])
            .Add(c => c.Stacked, true)
            .Add(c => c.Labels, new[] { "Q1", "Q2" }));

        // Every stacked segment is still drawn with a real height.
        var bars = cut.FindAll("rect.blaze-chart__bar");
        Assert.Equal(4, bars.Count);
        Assert.All(bars, b =>
            Assert.True(int.Parse(b.GetAttribute("height")!, System.Globalization.CultureInfo.InvariantCulture) > 0));

        // The axis extends into the negatives (a negative tick label is present),
        // proving it did not collapse to the degenerate [0, 1] domain.
        var tickTexts = cut.FindAll("text").Select(t => t.TextContent).ToList();
        Assert.Contains(tickTexts, t => t.StartsWith('-'));
    }

    // F3: tick labels format with an invariant '.' decimal separator, not the
    // current culture's separator (these files ship to consumers via the registry).
    [Fact]
    public void BarChart_FractionalTicks_UseInvariantDecimalPoint()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<BarChart>(ps => ps
            .Add(c => c.Values, new double[] { 0.5 }));

        var texts = cut.FindAll("text").Select(t => t.TextContent).ToList();
        // Ticks over [0, 0.6] step 0.2 -> "0.2" formatted with '.' regardless of culture.
        Assert.Contains("0.2", texts);
    }

    // F2: one positive value among zeros is a 100%-effective slice; it must render
    // as a full circle, not a degenerate arc whose endpoints coincide (blank).
    [Fact]
    public void PieChart_OneEffectiveSliceAmongZeros_RendersFullCircle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<PieChart>(ps => ps
            .Add(c => c.Values, new double[] { 100, 0 })
            .Add(c => c.Labels, new[] { "All", "None" }));

        Assert.Single(cut.FindAll("circle.blaze-chart__slice"));
        Assert.Empty(cut.FindAll("path.blaze-chart__slice"));
    }
}
