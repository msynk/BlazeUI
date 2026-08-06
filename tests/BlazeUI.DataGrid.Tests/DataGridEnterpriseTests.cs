using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

/// <summary>
/// Tests for the enterprise layout features: column resize/reorder/pinning, the
/// serializable grid state, ARIA grid semantics with roving-tabindex keyboard
/// navigation, and the Excel-like per-column value filter menu.
/// </summary>
public sealed class DataGridEnterpriseTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
    [
        new("Bob", 30),
        new("Ada", 40),
        new("Cara", 20),
    ];

    // Interop (focusGridCell, resize measuring) runs during navigation; loose
    // mode turns those imports/calls into recorded no-ops.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<DataGrid<Person>> RenderGrid(
        BunitContext ctx,
        Action<Bunit.ComponentParameterCollectionBuilder<DataGrid<Person>>>? configure = null,
        Action<Bunit.ComponentParameterCollectionBuilder<DataGridColumn<Person, string>>>? name = null,
        Action<Bunit.ComponentParameterCollectionBuilder<DataGridColumn<Person, int>>>? age = null) =>
        ctx.Render<DataGrid<Person>>(ps =>
        {
            ps.Add(g => g.Items, People)
                .AddChildContent<DataGridColumn<Person, string>>(c =>
                {
                    c.Add(x => x.Title, "Name").Add(x => x.Value, (Func<Person, string>)(p => p.Name));
                    name?.Invoke(c);
                })
                .AddChildContent<DataGridColumn<Person, int>>(c =>
                {
                    c.Add(x => x.Title, "Age").Add(x => x.Value, (Func<Person, int>)(p => p.Age));
                    age?.Invoke(c);
                });
            configure?.Invoke(ps);
        });

    private static string[] FirstColumn(IRenderedComponent<DataGrid<Person>> cut)
        => cut.FindAll("tbody tr td[role=gridcell]:first-of-type").Select(td => td.TextContent.Trim()).ToArray();

    // ----- ARIA grid semantics + roving tabindex -------------------------------

    [Fact]
    public void Grid_ExposesGridRoles_RowAndColCounts_AndASingleActiveCell()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var table = cut.Find("table");
        Assert.Equal("grid", table.GetAttribute("role"));
        // aria-rowcount counts the header row too: 3 data rows + 1 header.
        Assert.Equal("4", table.GetAttribute("aria-rowcount"));
        Assert.Equal("2", table.GetAttribute("aria-colcount"));

        Assert.All(cut.FindAll("thead th"), th => Assert.Equal("columnheader", th.GetAttribute("role")));
        Assert.All(cut.FindAll("tbody tr"), tr => Assert.Equal("row", tr.GetAttribute("role")));
        Assert.All(cut.FindAll("tbody td"), td => Assert.Equal("gridcell", td.GetAttribute("role")));

        // Roving tabindex: exactly one cell is the single tab stop into the grid.
        Assert.Single(cut.FindAll("table [tabindex='0']"));
        Assert.Equal("0", cut.Find("thead th").GetAttribute("tabindex"));
    }

    [Fact]
    public void ArrowKeys_MoveTheActiveCell_AndFocusItThroughInterop()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        // Start at the first header cell; move right then down into the body.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.Equal("-1", cut.FindAll("thead th")[0].GetAttribute("tabindex"));
        Assert.Equal("0", cut.FindAll("thead th")[1].GetAttribute("tabindex"));

        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        var active = Assert.Single(cut.FindAll("table [tabindex='0']"));
        Assert.Equal("gridcell", active.GetAttribute("role"));
        Assert.Equal("1", active.GetAttribute("data-blaze-row"));
        Assert.Equal("1", active.GetAttribute("data-blaze-col"));

        // The active cell is focused (and scrolled into view) via the JS helper.
        cut.WaitForAssertion(() =>
            Assert.Contains(ctx.JSInterop.Invocations, i => i.Identifier == "focusGridCell"));
    }

    // ----- Column resize -------------------------------------------------------

    [Fact]
    public void ResizeHandle_HasSeparatorSemantics_AndKeyboardAdjustsWidth()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.ResizableColumns, true));

        var handle = cut.FindAll(".blaze-grid__resizer")[0];
        Assert.Equal("separator", handle.GetAttribute("role"));
        Assert.Equal("vertical", handle.GetAttribute("aria-orientation"));
        // Roving model: the handle is NOT in the tab sequence (single tab stop).
        Assert.Equal("-1", handle.GetAttribute("tabindex"));
        Assert.Equal("Resize Name", handle.GetAttribute("aria-label"));

        // No explicit width yet.
        Assert.DoesNotContain("width:", cut.FindAll("thead th")[0].GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);

        // ArrowRight grows the column by one step from the default width (150 -> 166).
        cut.FindAll(".blaze-grid__resizer")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.Contains("width:166px", cut.FindAll("thead th")[0].GetAttribute("style"), StringComparison.Ordinal);

        // ArrowLeft shrinks it back a step; only this column is affected.
        cut.FindAll(".blaze-grid__resizer")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });
        Assert.Contains("width:150px", cut.FindAll("thead th")[0].GetAttribute("style"), StringComparison.Ordinal);
        Assert.DoesNotContain("width:", cut.FindAll("thead th")[1].GetAttribute("style") ?? string.Empty, StringComparison.Ordinal);
    }

    // ----- Column reorder ------------------------------------------------------

    [Fact]
    public void CtrlArrow_ReordersColumns_AndRaisesTheEvent()
    {
        using var ctx = CreateContext();
        DataGridColumnReordered? moved = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.ReorderableColumns, true)
            .Add(g => g.OnColumnReordered, (DataGridColumnReordered e) => moved = e));

        Assert.Equal(new[] { "Name", "Age" }, cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ToArray());

        // Active cell defaults to the first header; move it one place to the right.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowRight", CtrlKey = true });

        Assert.Equal(new[] { "Age", "Name" }, cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ToArray());
        Assert.Equal(new[] { "30", "40", "20" }, FirstColumn(cut)); // Age is now the first body column
        Assert.NotNull(moved);
        Assert.Equal("Name", moved!.ColumnKey);
        Assert.Equal(0, moved.OldIndex);
        Assert.Equal(1, moved.NewIndex);
    }

    // ----- Column pinning ------------------------------------------------------

    [Fact]
    public void PinnedColumns_AreSticky_WithAccumulatedOffsets_AndSurviveReorder()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(
            ctx,
            ps => ps.Add(g => g.ReorderableColumns, true),
            name: c => c.Add(x => x.Pinned, DataGridPinPosition.Left).Add(x => x.Width, (double?)100),
            age: c => c.Add(x => x.Pinned, DataGridPinPosition.Left).Add(x => x.Width, (double?)80));

        // Two left-pinned columns: first sticks at 0, the second past the first's width.
        var nameStyle = cut.FindAll("thead th")[0].GetAttribute("style")!;
        var ageStyle = cut.FindAll("thead th")[1].GetAttribute("style")!;
        Assert.Contains("position:sticky", nameStyle, StringComparison.Ordinal);
        Assert.Contains("left:0px", nameStyle, StringComparison.Ordinal);
        Assert.Contains("width:100px", nameStyle, StringComparison.Ordinal);
        Assert.Contains("position:sticky", ageStyle, StringComparison.Ordinal);
        Assert.Contains("left:100px", ageStyle, StringComparison.Ordinal);

        // The body cells are sticky too, so pinned columns stay aligned when scrolled.
        Assert.All(cut.FindAll("tbody tr"), tr =>
            Assert.Contains("position:sticky", tr.QuerySelectorAll("td")[0].GetAttribute("style"), StringComparison.Ordinal));

        // Reordering the columns keeps them pinned (order swaps, stickiness remains).
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowRight", CtrlKey = true });
        Assert.Equal(new[] { "Age", "Name" }, cut.FindAll("thead th").Select(th => th.TextContent.Trim()).ToArray());
        Assert.All(cut.FindAll("thead th"), th =>
            Assert.Contains("position:sticky", th.GetAttribute("style"), StringComparison.Ordinal));
    }

    // ----- State persistence ---------------------------------------------------

    [Fact]
    public async Task State_RoundTripsLosslessly_AndSetStateIsANoOp()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.ResizableColumns, true));

        cut.FindAll("thead th button")[0].Click();                                   // sort Name ascending
        cut.FindAll(".blaze-grid__resizer")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }); // width 166

        var state = cut.Instance.GetState();
        Assert.Equal("Name", state.SortColumnKey);
        Assert.False(state.SortDescending);
        Assert.Equal(166d, Assert.Single(state.Columns, c => c.Key == "Name").Width);

        // JSON round-trips losslessly through the source-generated context.
        var json = state.ToJson();
        var back = DataGridState.FromJson(json);
        Assert.NotNull(back);
        Assert.Equal(json, back!.ToJson());

        // Applying the captured state changes nothing (idempotent no-op).
        await cut.InvokeAsync(() => cut.Instance.SetStateAsync(state));
        Assert.Equal(json, cut.Instance.GetState().ToJson());
    }

    [Fact]
    public async Task SetState_IgnoresUnknownColumns_AndAppliesKnownLayout()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var state = new DataGridState
        {
            Columns =
            [
                new DataGridColumnState("Ghost", 200, true, DataGridPinPosition.Left),
                new DataGridColumnState("Name", 120, false, DataGridPinPosition.Right),
            ],
        };

        await cut.InvokeAsync(() => cut.Instance.SetStateAsync(state));

        var applied = cut.Instance.GetState();
        Assert.DoesNotContain(applied.Columns, c => c.Key == "Ghost");        // unknown key ignored
        var name = Assert.Single(applied.Columns, c => c.Key == "Name");
        Assert.Equal(120d, name.Width);
        Assert.False(name.Visible);
        Assert.Equal(DataGridPinPosition.Right, name.Pinned);

        // A hidden column is not rendered as a header.
        Assert.DoesNotContain(cut.FindAll("thead th"), th => th.TextContent.Trim().StartsWith("Name", StringComparison.Ordinal));
    }

    [Fact]
    public void OnStateChanged_Fires_OnSort_Paging_Resize_AndFilter()
    {
        using var ctx = CreateContext();
        var count = 0;
        DataGridState? last = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.PageSize, 2)
            .Add(g => g.ResizableColumns, true)
            .Add(g => g.FilterableColumns, true)
            .Add(g => g.OnStateChanged, (DataGridState s) => { last = s; count++; }));

        cut.FindAll("thead th button")[0].Click(); // sort
        Assert.True(count >= 1);
        Assert.Equal("Name", last!.SortColumnKey);

        var afterSort = count;
        cut.FindAll(".blaze-grid__pager button")[1].Click(); // next page
        Assert.True(count > afterSort);
        Assert.Equal(1, last!.PageIndex);

        var afterPage = count;
        cut.FindAll(".blaze-grid__resizer")[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }); // resize
        Assert.True(count > afterPage);

        var afterResize = count;
        cut.Find(".blaze-grid__filtertrigger").Click();
        cut.FindAll(".blaze-grid__filteractions button")[1].Click(); // apply filter (no change still commits)
        Assert.True(count > afterResize);
    }

    // ----- Excel-like value filter menu ---------------------------------------

    [Fact]
    public void FilterMenu_Opens_NarrowsRows_ClosesOnEscape_AndIsPartOfState()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.FilterableColumns, true));

        var trigger = cut.Find(".blaze-grid__filtertrigger");
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        trigger.Click();
        Assert.Equal("true", cut.Find(".blaze-grid__filtertrigger").GetAttribute("aria-expanded"));
        Assert.NotEmpty(cut.FindAll(".blaze-grid__filtermenu"));

        // Distinct values are listed alphabetically: Ada, Bob, Cara. Uncheck Bob.
        var options = cut.FindAll(".blaze-grid__filterlist input[type=checkbox]");
        Assert.Equal(3, options.Count);
        cut.FindAll(".blaze-grid__filterlist input[type=checkbox]")[1].Change(false);

        // Apply narrows the rows to the still-checked values.
        cut.FindAll(".blaze-grid__filteractions button")[1].Click();
        Assert.Equal(new[] { "Ada", "Cara" }, FirstColumn(cut));

        // The applied filter is captured in the serializable state.
        var filters = cut.Instance.GetState().ColumnFilters;
        Assert.True(filters.ContainsKey("Name"));
        Assert.DoesNotContain("Bob", filters["Name"]);
        Assert.Contains("Ada", filters["Name"]);

        // Reopen and dismiss with Escape - the menu closes.
        cut.Find(".blaze-grid__filtertrigger").Click();
        Assert.NotEmpty(cut.FindAll(".blaze-grid__filtermenu"));
        cut.Find(".blaze-grid__filtermenu").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(cut.FindAll(".blaze-grid__filtermenu"));
    }
}
