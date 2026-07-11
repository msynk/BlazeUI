using BlazeUI.Blocks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Blocks.Tests;

public sealed class BlocksTests
{
    [Theory]
    [InlineData(Trend.Up, "blaze-stat__delta--up")]
    [InlineData(Trend.Down, "blaze-stat__delta--down")]
    [InlineData(Trend.Neutral, "blaze-stat__delta--neutral")]
    public void StatCard_Delta_UsesTrendClass(Trend trend, string expectedClass)
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<StatCard>(ps => ps
            .Add(s => s.Label, "Revenue")
            .Add(s => s.Value, "$42,318")
            .Add(s => s.Delta, "12.5%")
            .Add(s => s.Trend, trend));

        var delta = cut.Find(".blaze-stat__delta");
        Assert.Contains(expectedClass, delta.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Contains("12.5%", delta.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void StatCard_RendersLabelAndValue()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<StatCard>(ps => ps
            .Add(s => s.Label, "Active users")
            .Add(s => s.Value, "3,942"));

        Assert.Contains("Active users", cut.Find(".blaze-stat__label").TextContent, StringComparison.Ordinal);
        Assert.Contains("3,942", cut.Find(".blaze-stat__value").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void StatCard_WithoutDelta_OmitsDeltaRow()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<StatCard>(ps => ps
            .Add(s => s.Label, "X")
            .Add(s => s.Value, "1"));

        Assert.Empty(cut.FindAll(".blaze-stat__delta"));
    }

    [Fact]
    public void PageHeader_RendersTitle_Description_AndActions()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<PageHeader>(ps => ps
            .Add(h => h.Title, "Dashboard")
            .Add(h => h.Description, "Overview")
            .Add(h => h.Actions, (RenderFragment)(builder => builder.AddMarkupContent(0, "<button>New</button>"))));

        Assert.Equal("Dashboard", cut.Find(".blaze-pageheader__title").TextContent);
        Assert.Equal("Overview", cut.Find(".blaze-pageheader__desc").TextContent);
        Assert.Contains("New", cut.Find(".blaze-pageheader__actions").TextContent, StringComparison.Ordinal);
    }
}
