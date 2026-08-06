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

    // The grid installs a JS keyboard guard on first render, so it needs the Core
    // interop module; loose mode turns that import (and the guard install) into a
    // recorded no-op.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<DataGrid<Person>> RenderGrid(BunitContext ctx) =>
        ctx.Render<DataGrid<Person>>(ps => ps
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
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var headers = cut.FindAll("thead th");
        Assert.Equal(2, headers.Count);
        Assert.StartsWith("Name", headers[0].TextContent.Trim(), StringComparison.Ordinal);
        Assert.StartsWith("Age", headers[1].TextContent.Trim(), StringComparison.Ordinal);

        Assert.Equal(3, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public void SortableHeaders_RenderRealButtons()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var buttons = cut.FindAll("thead th button");
        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("button", b.GetAttribute("type")));
    }

    [Fact]
    public void NonSortableHeader_HasNoButton()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Sortable, false)
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Empty(cut.FindAll("thead th button"));
        Assert.StartsWith("Name", cut.Find("thead th").TextContent.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void Unsorted_PreservesItemOrder_AndOmitsAriaSort()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        Assert.Equal(new[] { "Bob", "Ada", "Cara" }, FirstColumn(cut));
        Assert.All(cut.FindAll("thead th"), th => Assert.False(th.HasAttribute("aria-sort")));
    }

    [Fact]
    public void ClickingHeaderButton_SortsAscending_ThenDescending()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        cut.FindAll("thead th button")[0].Click();
        Assert.Equal(new[] { "Ada", "Bob", "Cara" }, FirstColumn(cut));
        Assert.Equal("ascending", cut.FindAll("thead th")[0].GetAttribute("aria-sort"));

        cut.FindAll("thead th button")[0].Click();
        Assert.Equal(new[] { "Cara", "Bob", "Ada" }, FirstColumn(cut));
        Assert.Equal("descending", cut.FindAll("thead th")[0].GetAttribute("aria-sort"));
    }

    [Fact]
    public void SortingByNumericColumn_UsesNaturalOrder()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        cut.FindAll("thead th button")[1].Click(); // Age ascending

        Assert.Equal(new[] { "Cara", "Bob", "Ada" }, FirstColumn(cut)); // 20, 30, 40
    }

    [Fact]
    public void QuickFilter_MatchesAcrossColumns()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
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
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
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
    public void Pager_IsANavLandmark_WithLiveStatus_AndDisabledEdges()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.PageSize, 2)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        var nav = cut.Find("nav.blaze-grid__pager");
        Assert.Equal("Pagination", nav.GetAttribute("aria-label"));
        Assert.Equal("polite", cut.Find(".blaze-grid__pageinfo").GetAttribute("aria-live"));

        // Page 1: Prev disabled, Next enabled; page 2: the other way around.
        var buttons = cut.FindAll(".blaze-grid__pager button");
        Assert.True(buttons[0].HasAttribute("disabled"));
        Assert.False(buttons[1].HasAttribute("disabled"));

        buttons[1].Click();

        buttons = cut.FindAll(".blaze-grid__pager button");
        Assert.False(buttons[0].HasAttribute("disabled"));
        Assert.True(buttons[1].HasAttribute("disabled"));
    }

    [Fact]
    public void GridStrings_AreLocalizable_ViaParameters()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.Filterable, true)
            .Add(g => g.PageSize, 2)
            .Add(g => g.SearchPlaceholder, "Suchen…")
            .Add(g => g.SearchLabel, "Suche")
            .Add(g => g.PrevText, "Zurück")
            .Add(g => g.NextText, "Weiter")
            .Add(g => g.PaginationLabel, "Seitennavigation")
            .Add(g => g.PageStatusFormat, "Seite {0} von {1}")
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        var search = cut.Find(".blaze-grid__toolbar input");
        Assert.Equal("Suchen…", search.GetAttribute("placeholder"));
        Assert.Equal("Suche", search.GetAttribute("aria-label"));
        Assert.Equal("Seitennavigation", cut.Find("nav.blaze-grid__pager").GetAttribute("aria-label"));
        Assert.Contains("Seite 1 von 2", cut.Find(".blaze-grid__pageinfo").TextContent, StringComparison.Ordinal);

        var pagerButtons = cut.FindAll(".blaze-grid__pager button");
        Assert.Contains("Zurück", pagerButtons[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Weiter", pagerButtons[1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyItems_ShowsEmptyText()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, Array.Empty<Person>())
            .Add(g => g.EmptyText, "Nothing here")
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Contains("Nothing here", cut.Find("td.blaze-grid__empty").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Table_ExposesAriaRowCount_ForTheKnownTotal()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.Filterable, true)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        // aria-rowcount includes the header row: 3 data rows + 1.
        Assert.Equal("4", cut.Find("table").GetAttribute("aria-rowcount"));

        // The quick filter narrows the announced total too (1 match + header).
        cut.Find("input").Input("ada");
        Assert.Equal("2", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Contains("1 item", cut.Find(".blaze-grid__status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void RemovingColumn_UnregistersIt_AndClearsItsSort()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        cut.FindAll("thead th button")[1].Click(); // sort by Age
        Assert.Equal("ascending", cut.FindAll("thead th")[1].GetAttribute("aria-sort"));

        // Re-render with only the Name column; the Age column disposes and unregisters.
        cut.Render(ps => ps
            .Add(g => g.Items, People)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        var header = Assert.Single(cut.FindAll("thead th"));
        Assert.StartsWith("Name", header.TextContent.Trim(), StringComparison.Ordinal);
        Assert.False(header.HasAttribute("aria-sort"));
        // The sort was cleared, so the original item order is restored.
        Assert.Equal(new[] { "Bob", "Ada", "Cara" }, FirstColumn(cut));
    }
}
