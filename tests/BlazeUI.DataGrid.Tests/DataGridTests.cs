using BlazeUI.DataGrid;
using Bunit;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

public sealed class DataGridTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
    [
        new("Bob", 30),
        new("Ada", 40),
        new("Cara", 20),
    ];

    private static IRenderedComponent<DataGrid<Person>> RenderGrid(TestContext ctx) =>
        ctx.RenderComponent<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name)))
            .AddChildContent<DataGridColumn<Person, int>>(c => c
                .Add(x => x.Title, "Age")
                .Add(x => x.Value, (Func<Person, int>)(p => p.Age))));

    private static string[] FirstColumn(IRenderedComponent<DataGrid<Person>> cut)
        => cut.FindAll("tbody tr td:first-child").Select(td => td.TextContent.Trim()).ToArray();

    [Fact]
    public void RegistersColumns_AndRendersHeadersAndRows()
    {
        using var ctx = new TestContext();
        var cut = RenderGrid(ctx);

        var headers = cut.FindAll("thead th");
        Assert.Equal(2, headers.Count);
        Assert.StartsWith("Name", headers[0].TextContent.Trim(), StringComparison.Ordinal);
        Assert.StartsWith("Age", headers[1].TextContent.Trim(), StringComparison.Ordinal);

        Assert.Equal(3, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public void Unsorted_PreservesItemOrder()
    {
        using var ctx = new TestContext();
        var cut = RenderGrid(ctx);

        Assert.Equal(new[] { "Bob", "Ada", "Cara" }, FirstColumn(cut));
    }

    [Fact]
    public void ClickingHeader_SortsAscending_ThenDescending()
    {
        using var ctx = new TestContext();
        var cut = RenderGrid(ctx);

        cut.FindAll("thead th")[0].Click();
        Assert.Equal(new[] { "Ada", "Bob", "Cara" }, FirstColumn(cut));
        Assert.Equal("ascending", cut.FindAll("thead th")[0].GetAttribute("aria-sort"));

        cut.FindAll("thead th")[0].Click();
        Assert.Equal(new[] { "Cara", "Bob", "Ada" }, FirstColumn(cut));
        Assert.Equal("descending", cut.FindAll("thead th")[0].GetAttribute("aria-sort"));
    }

    [Fact]
    public void SortingByNumericColumn_UsesNaturalOrder()
    {
        using var ctx = new TestContext();
        var cut = RenderGrid(ctx);

        cut.FindAll("thead th")[1].Click(); // Age ascending

        Assert.Equal(new[] { "Cara", "Bob", "Ada" }, FirstColumn(cut)); // 20, 30, 40
    }

    [Fact]
    public void QuickFilter_MatchesAcrossColumns()
    {
        using var ctx = new TestContext();
        var cut = ctx.RenderComponent<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.Filterable, true)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name)))
            .AddChildContent<DataGridColumn<Person, int>>(c => c
                .Add(x => x.Title, "Age")
                .Add(x => x.Value, (Func<Person, int>)(p => p.Age))));

        cut.Find("input").Input("ada"); // case-insensitive, matches "Ada"

        Assert.Equal(new[] { "Ada" }, FirstColumn(cut));
        Assert.Contains("1 item", cut.Find(".blaze-grid__count").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Paging_LimitsRows_AndNextAdvancesPage()
    {
        using var ctx = new TestContext();
        var cut = ctx.RenderComponent<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People) // Bob, Ada, Cara
            .Add(g => g.PageSize, 2)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Equal(2, cut.FindAll("tbody tr").Count);
        Assert.Contains("Page 1 of 2", cut.Find(".blaze-grid__pageinfo").TextContent, StringComparison.Ordinal);

        // Click Next (second pager button).
        cut.FindAll(".blaze-grid__pager button")[1].Click();

        Assert.Equal(new[] { "Cara" }, FirstColumn(cut));
        Assert.Contains("Page 2 of 2", cut.Find(".blaze-grid__pageinfo").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyItems_ShowsEmptyText()
    {
        using var ctx = new TestContext();
        var cut = ctx.RenderComponent<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, Array.Empty<Person>())
            .Add(g => g.EmptyText, "Nothing here")
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Contains("Nothing here", cut.Find("td.blaze-grid__empty").TextContent, StringComparison.Ordinal);
    }
}
