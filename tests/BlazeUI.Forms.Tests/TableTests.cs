using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the styled Table primitive.
public sealed class TableTests
{
    private const string BodyMarkup =
        "<thead><tr><th>Name</th></tr></thead><tbody><tr><td>Ada</td></tr></tbody>";

    [Fact]
    public void Table_RendersTableInsideContainer_WithChildContent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Table>(ps => ps.AddChildContent(BodyMarkup));

        Assert.NotNull(cut.Find(".blaze-table-container"));
        var table = cut.Find("table.blaze-table");
        Assert.Contains("blaze-table--md", table.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("Ada", cut.Find("tbody td").TextContent);
    }

    [Fact]
    public void Table_Caption_RendersSemanticCaption()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Table>(ps => ps
            .Add(t => t.Caption, "Users")
            .AddChildContent(BodyMarkup));

        Assert.Equal("Users", cut.Find("table > caption").TextContent);
    }

    [Fact]
    public void Table_Variants_AddClasses()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Table>(ps => ps
            .Add(t => t.Striped, true)
            .Add(t => t.Hoverable, true)
            .Add(t => t.StickyHeader, true)
            .Add(t => t.Size, Size.Small)
            .AddChildContent(BodyMarkup));

        var cls = cut.Find("table.blaze-table").GetAttribute("class");
        Assert.Contains("is-striped", cls, StringComparison.Ordinal);
        Assert.Contains("is-hoverable", cls, StringComparison.Ordinal);
        Assert.Contains("is-sticky", cls, StringComparison.Ordinal);
        Assert.Contains("blaze-table--sm", cls, StringComparison.Ordinal);
    }

    [Fact]
    public void Table_StickyHeaderWithMaxHeight_SetsContainerStyle()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Table>(ps => ps
            .Add(t => t.StickyHeader, true)
            .Add(t => t.MaxHeight, "12rem")
            .AddChildContent(BodyMarkup));

        var style = cut.Find(".blaze-table-container").GetAttribute("style");
        Assert.Contains("max-block-size:12rem", style, StringComparison.Ordinal);
        Assert.Contains("overflow:auto", style, StringComparison.Ordinal);
    }
}
