using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

/// <summary>
/// Regression tests for the reviewed DataGrid fixes: single tab stop including
/// resize handles, keyboard resize through the roving header, the filter menu's
/// Clear action and open-focus, the distinct-value cache and cap, unique effective
/// keys for duplicate-title columns, duplicate value-equal rows, absolute
/// aria-rowindex and the keydown guard install.
/// </summary>
public sealed class DataGridReviewFixTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
    [
        new("Bob", 30),
        new("Ada", 40),
        new("Cara", 20),
    ];

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<DataGrid<Person>> RenderGrid(
        BunitContext ctx,
        Action<Bunit.ComponentParameterCollectionBuilder<DataGrid<Person>>>? configure = null) =>
        ctx.Render<DataGrid<Person>>(ps =>
        {
            ps.Add(g => g.Items, People)
                .AddChildContent<DataGridColumn<Person, string>>(c => c
                    .Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name)))
                .AddChildContent<DataGridColumn<Person, int>>(c => c
                    .Add(x => x.Title, "Age").Add(x => x.Value, (Func<Person, int>)(p => p.Age)));
            configure?.Invoke(ps);
        });

    private static string[] FirstColumn(IRenderedComponent<DataGrid<Person>> cut)
        => cut.FindAll("tbody tr td[role=gridcell]:first-of-type").Select(td => td.TextContent.Trim()).ToArray();

    // ----- P2-4: single tab stop, resizers excluded from the tab sequence --------

    [Fact]
    public void SingleTabStop_IncludingResizeHandles()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.ResizableColumns, true));

        // Resize handles are present but out of the tab sequence.
        Assert.NotEmpty(cut.FindAll(".blaze-grid__resizer"));
        Assert.All(cut.FindAll(".blaze-grid__resizer"), h => Assert.Equal("-1", h.GetAttribute("tabindex")));

        // Exactly one tabindex=0 across the WHOLE grid, resizers included.
        Assert.Single(cut.FindAll("table [tabindex='0']"));
    }

    [Fact]
    public void AltArrow_OnActiveHeader_ResizesTheColumn()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.ResizableColumns, true));

        // Active cell defaults to the first header. Alt+Right grows it a step.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowRight", AltKey = true });
        Assert.Contains("width:166px", cut.FindAll("thead th")[0].GetAttribute("style"), StringComparison.Ordinal);

        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", AltKey = true });
        Assert.Contains("width:150px", cut.FindAll("thead th")[0].GetAttribute("style"), StringComparison.Ordinal);
    }

    // ----- P2-5: the keydown guard is installed ---------------------------------

    [Fact]
    public void GridKeyGuard_IsInstalledOnFirstRender()
    {
        using var ctx = CreateContext();
        RenderGrid(ctx);

        Assert.Contains(ctx.JSInterop.Invocations, i => i.Identifier == "installGridKeyGuard");
    }

    // ----- P2-3: the filter menu Clear action removes the filter -----------------

    [Fact]
    public void FilterMenu_Clear_RemovesTheFilter_AndRestoresRows()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.FilterableColumns, true));

        // Apply a filter that keeps only Ada.
        cut.Find(".blaze-grid__filtertrigger").Click();
        var boxes = cut.FindAll(".blaze-grid__filterlist input[type=checkbox]");
        Assert.Equal(3, boxes.Count);
        cut.FindAll(".blaze-grid__filterlist input[type=checkbox]")[1].Change(false); // uncheck Bob
        cut.FindAll(".blaze-grid__filterlist input[type=checkbox]")[2].Change(false); // uncheck Cara
        cut.FindAll(".blaze-grid__filteractions button")[1].Click(); // Apply
        Assert.Equal(new[] { "Ada" }, FirstColumn(cut));
        Assert.True(cut.Instance.GetState().ColumnFilters.ContainsKey("Name"));

        // Reopen and click Clear (first action button): the filter is removed.
        cut.Find(".blaze-grid__filtertrigger").Click();
        cut.FindAll(".blaze-grid__filteractions button")[0].Click(); // Clear

        Assert.Empty(cut.FindAll(".blaze-grid__filtermenu"));
        Assert.Equal(new[] { "Bob", "Ada", "Cara" }, FirstColumn(cut));
        Assert.False(cut.Instance.GetState().ColumnFilters.ContainsKey("Name"));
    }

    // ----- P2-7: opening the filter menu moves focus into it ---------------------

    [Fact]
    public void FilterMenu_Open_MovesFocusIntoTheMenu()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.FilterableColumns, true));

        cut.Find(".blaze-grid__filtertrigger").Click();

        // The search box receives focus via ElementReference.FocusAsync (a
        // domWrapper.focus interop call), so the menu is keyboard-operable at once.
        cut.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i =>
                i.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase)));
    }

    // ----- P2-8: distinct values computed once per open, and the render cap ------

    [Fact]
    public void FilterMenu_DistinctValues_ComputedOncePerOpen_NotPerKeystroke()
    {
        using var ctx = CreateContext();
        var calls = 0;

        // Value counts calls; a ChildContent template renders cells WITHOUT calling
        // Value, so the only caller of Value is the distinct-value computation.
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.FilterableColumns, true)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => { calls++; return p.Name; }))
                .Add(x => x.ChildContent, (RenderFragment<Person>)(p => b => b.AddContent(0, p.Name)))));

        cut.Find(".blaze-grid__filtertrigger").Click(); // computes distinct once
        Assert.True(calls > 0);

        var afterOpen = calls;
        var search = cut.Find(".blaze-grid__filtersearch");
        search.Input("a");
        search.Input("ad");
        search.Input("ada");

        // Typing filters the cached list; it must NOT recompute distinct values.
        Assert.Equal(afterOpen, calls);
    }

    [Fact]
    public void FilterMenu_CapsRenderedValues_WithATruncationNote()
    {
        using var ctx = CreateContext();
        var many = Enumerable.Range(0, 10).Select(i => new Person($"P{i:00}", i)).ToArray();

        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, many)
            .Add(g => g.FilterableColumns, true)
            .Add(g => g.MaxFilterValues, 3)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        cut.Find(".blaze-grid__filtertrigger").Click();

        Assert.Equal(3, cut.FindAll(".blaze-grid__filterlist input[type=checkbox]").Count);
        Assert.NotEmpty(cut.FindAll(".blaze-grid__filternote"));
    }

    // ----- P2-9: duplicate-title columns get unique effective keys ---------------

    [Fact]
    public async Task DuplicateColumnTitles_GetUniqueKeys_AndStateRoundTrips()
    {
        using var ctx = CreateContext();

        // Two columns share the title "Name" (hence the same natural key).
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name)))
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name.ToUpperInvariant()))));

        // data-blaze-colkey is unique per header (resize targets the right column).
        var keys = cut.FindAll("thead th[data-blaze-colkey]")
            .Select(th => th.GetAttribute("data-blaze-colkey"))
            .ToArray();
        Assert.Equal(2, keys.Length);
        Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());

        // GetState carries unique keys and SetState round-trips without throwing
        // (the internal ToDictionary would otherwise collide).
        var state = cut.Instance.GetState();
        Assert.Equal(state.Columns.Count, state.Columns.Select(c => c.Key).Distinct(StringComparer.Ordinal).Count());
        await cut.InvokeAsync(() => cut.Instance.SetStateAsync(state));
        Assert.Equal(2, cut.FindAll("thead th[data-blaze-colkey]").Count);
    }

    // ----- P2-13: value-equal rows render (no @key collision) --------------------

    [Fact]
    public void ValueEqualRows_Render_WithoutDuplicateKeyCrash()
    {
        using var ctx = CreateContext();
        // Two records that compare equal would collide as @key="item".
        var dupes = new[] { new Person("Bob", 30), new Person("Bob", 30) };

        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, dupes)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Equal(2, cut.FindAll("tbody tr").Count);
        Assert.Equal(new[] { "Bob", "Bob" }, FirstColumn(cut));
    }

    // ----- P2-10/P2-11: aria-rowindex is absolute (in-memory paging) -------------

    [Fact]
    public void AriaRowIndex_IsAbsolute_AcrossPages()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.PageSize, 2)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        // Header is aria-rowindex=1; page 1 data rows are 2 and 3.
        Assert.Equal("1", cut.Find("thead tr").GetAttribute("aria-rowindex"));
        Assert.Equal("2", cut.FindAll("tbody tr")[0].GetAttribute("aria-rowindex"));

        // Page 2's single row keeps the absolute index 4, not restarting at 2.
        cut.FindAll(".blaze-grid__pager button")[1].Click();
        Assert.Equal("4", cut.FindAll("tbody tr")[0].GetAttribute("aria-rowindex"));
    }
}
