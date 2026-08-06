using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

/// <summary>
/// Tests for row selection: single mode (row click + keyboard, binding),
/// multiple mode (checkbox column, select-all with indeterminate state), and
/// selection preservation across paging.
/// </summary>
public sealed class DataGridSelectionTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
    [
        new("Bob", 30),
        new("Ada", 40),
        new("Cara", 20),
    ];

    // The select-all checkbox pushes its indeterminate state through the
    // blazeui-core.js module; loose mode makes the import a no-op stub.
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
                    .Add(x => x.Title, "Name")
                    .Add(x => x.Value, (Func<Person, string>)(p => p.Name)));
            configure?.Invoke(ps);
        });

    [Fact]
    public void NoneMode_RendersNoSelectionAffordances()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        Assert.Empty(cut.FindAll("input[type=checkbox]"));
        Assert.All(cut.FindAll("tbody tr"), r => Assert.False(r.HasAttribute("aria-selected")));
        Assert.All(cut.FindAll("tbody tr"), r => Assert.False(r.HasAttribute("tabindex")));
    }

    [Fact]
    public void SingleMode_RowsAreFocusable_AndClickTogglesSelection()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.SelectionMode, DataGridSelectionMode.Single));

        var rows = cut.FindAll("tbody tr");
        // Focus now lives on the roving-tabindex active cell, not the row itself.
        Assert.All(rows, r => Assert.False(r.HasAttribute("tabindex")));
        Assert.All(rows, r => Assert.Equal("false", r.GetAttribute("aria-selected")));

        cut.FindAll("tbody tr")[1].Click();
        Assert.Equal("true", cut.FindAll("tbody tr")[1].GetAttribute("aria-selected"));
        Assert.Contains("is-selected", cut.FindAll("tbody tr")[1].ClassList);

        // Clicking another row moves the single selection.
        cut.FindAll("tbody tr")[0].Click();
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));
        Assert.Equal("false", cut.FindAll("tbody tr")[1].GetAttribute("aria-selected"));

        // Clicking the selected row again deselects it.
        cut.FindAll("tbody tr")[0].Click();
        Assert.All(cut.FindAll("tbody tr"), r => Assert.Equal("false", r.GetAttribute("aria-selected")));
    }

    [Fact]
    public void SingleMode_EnterAndSpace_ToggleSelection()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.SelectionMode, DataGridSelectionMode.Single));

        // Keyboard selection is grid-level now: move the active cell onto the first
        // data row, then Enter/Space toggles that row's selection.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = " " });
        Assert.Equal("false", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        // A plain arrow key just moves the active cell; it never toggles selection.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        Assert.Equal("false", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));
        Assert.Equal("false", cut.FindAll("tbody tr")[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void SingleMode_RaisesSelectedItemChanged_AndAcceptsPresetSelection()
    {
        using var ctx = CreateContext();
        Person? selected = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Single)
            .Add(g => g.SelectedItemChanged, (Person? p) => selected = p));

        cut.FindAll("tbody tr")[2].Click();
        Assert.Equal(People[2], selected);

        cut.FindAll("tbody tr")[2].Click();
        Assert.Null(selected);

        // A preset SelectedItems parameter pre-selects the row.
        var preset = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Single)
            .Add(g => g.SelectedItems, new[] { People[1] }));
        Assert.Equal("true", preset.FindAll("tbody tr")[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void SingleMode_EventOnly_ParentReRenderDoesNotClearSelection()
    {
        using var ctx = CreateContext();
        Person? emitted = null;

        // Event-only usage: only SelectedItemChanged is handled; SelectedItem is
        // never bound, so it stays null across re-renders.
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.SelectionMode, DataGridSelectionMode.Single)
            .Add(g => g.SelectedItemChanged, (Person? p) => emitted = p)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        cut.FindAll("tbody tr")[1].Click();
        Assert.Equal(People[1], emitted);
        Assert.Equal("true", cut.FindAll("tbody tr")[1].GetAttribute("aria-selected"));

        // A parent re-render that re-passes the same (unchanged, null) SelectedItem
        // must not wipe the interaction-driven selection.
        cut.Render(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.SelectionMode, DataGridSelectionMode.Single)
            .Add(g => g.SelectedItemChanged, (Person? p) => emitted = p)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Equal("true", cut.FindAll("tbody tr")[1].GetAttribute("aria-selected"));
    }

    [Fact]
    public void SingleMode_SpaceSelects_AndRowClickStillSelects()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.SelectionMode, DataGridSelectionMode.Single));

        // Space on the active data cell selects its row.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = " " });
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        // Plain row click continues to move the single selection.
        cut.FindAll("tbody tr")[2].Click();
        Assert.Equal("true", cut.FindAll("tbody tr")[2].GetAttribute("aria-selected"));
        Assert.Equal("false", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));
    }

    [Fact]
    public void MultipleMode_RendersCheckboxColumn_WithAccessibleLabels()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.SelectionMode, DataGridSelectionMode.Multiple));

        var selectAll = cut.Find("thead input[type=checkbox]");
        Assert.Equal("Select all rows on this page", selectAll.GetAttribute("aria-label"));

        var rowBoxes = cut.FindAll("tbody input[type=checkbox]");
        Assert.Equal(3, rowBoxes.Count);
        Assert.All(rowBoxes, b => Assert.Equal("Select row", b.GetAttribute("aria-label")));
    }

    [Fact]
    public void MultipleMode_CheckboxToggles_ButRowClickDoesNot()
    {
        using var ctx = CreateContext();
        IReadOnlyCollection<Person>? selected = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.SelectedItemsChanged, (IReadOnlyCollection<Person> s) => selected = s));

        // Row click must not toggle (protects text selection in multiple mode).
        cut.FindAll("tbody tr")[0].Click();
        Assert.Null(selected);
        Assert.Equal("false", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        cut.FindAll("tbody input[type=checkbox]")[0].Change(true);
        Assert.Equal(People[0], Assert.Single(selected!));
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        cut.FindAll("tbody input[type=checkbox]")[0].Change(false);
        Assert.Empty(selected!);
    }

    [Fact]
    public void MultipleMode_SelectAll_TogglesAllRowsOnThePage()
    {
        using var ctx = CreateContext();
        IReadOnlyCollection<Person>? selected = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.SelectedItemsChanged, (IReadOnlyCollection<Person> s) => selected = s));

        cut.Find("thead input[type=checkbox]").Change(true);
        Assert.Equal(3, selected!.Count);
        Assert.True(cut.Find("thead input[type=checkbox]").HasAttribute("checked"));

        cut.Find("thead input[type=checkbox]").Change(false);
        Assert.Empty(selected);
    }

    [Fact]
    public void MultipleMode_SelectAllHeader_IsKeyboardOperableViaRoving()
    {
        using var ctx = CreateContext();
        IReadOnlyCollection<Person>? selected = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.SelectedItemsChanged, (IReadOnlyCollection<Person> s) => selected = s));

        // The active roving cell defaults to the select-all header (row 0, col 0);
        // Space activates it even though the checkbox itself is tabindex=-1.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = " " });
        Assert.Equal(3, selected!.Count);

        // Space again clears the page selection.
        cut.Find("table").KeyDown(new KeyboardEventArgs { Key = " " });
        Assert.Empty(selected);
    }

    [Fact]
    public void MultipleMode_SelectAll_IsScopedToTheCurrentPage()
    {
        using var ctx = CreateContext();
        IReadOnlyCollection<Person>? selected = null;
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.PageSize, 2)
            .Add(g => g.SelectedItemsChanged, (IReadOnlyCollection<Person> s) => selected = s));

        cut.Find("thead input[type=checkbox]").Change(true);

        // Only the two rows on page 1, not the whole data set.
        Assert.Equal(2, selected!.Count);
        Assert.Contains(People[0], selected);
        Assert.Contains(People[1], selected);

        // Page 2's select-all is unchecked because its row is not selected.
        cut.FindAll(".blaze-grid__pager button")[1].Click();
        Assert.False(cut.Find("thead input[type=checkbox]").HasAttribute("checked"));
    }

    [Fact]
    public void MultipleMode_PartialSelection_PushesIndeterminateThroughJs()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.SelectionMode, DataGridSelectionMode.Multiple));

        cut.FindAll("tbody input[type=checkbox]")[0].Change(true);

        cut.WaitForAssertion(() =>
        {
            var invocations = ctx.JSInterop.Invocations.Where(i => i.Identifier == "setIndeterminate").ToList();
            Assert.NotEmpty(invocations);
            Assert.True((bool)invocations[^1].Arguments[1]!);
        });

        // Selecting the remaining rows clears the mixed state again.
        cut.FindAll("tbody input[type=checkbox]")[1].Change(true);
        cut.FindAll("tbody input[type=checkbox]")[2].Change(true);

        cut.WaitForAssertion(() =>
        {
            var invocations = ctx.JSInterop.Invocations.Where(i => i.Identifier == "setIndeterminate").ToList();
            Assert.False((bool)invocations[^1].Arguments[1]!);
        });
    }

    [Fact]
    public void Selection_IsPreservedAcrossPaging()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.PageSize, 2));

        cut.FindAll("tbody input[type=checkbox]")[0].Change(true); // select Bob on page 1

        cut.FindAll(".blaze-grid__pager button")[1].Click(); // page 2
        Assert.False(cut.Find("tbody input[type=checkbox]").HasAttribute("checked"));

        cut.FindAll(".blaze-grid__pager button")[0].Click(); // back to page 1
        Assert.True(cut.FindAll("tbody input[type=checkbox]")[0].HasAttribute("checked"));
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));
    }

    [Fact]
    public void SelectionLabels_AreLocalizable_ViaParameters()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.SelectAllLabel, "Alle auswählen")
            .Add(g => g.SelectRowLabel, "Zeile auswählen"));

        Assert.Equal("Alle auswählen", cut.Find("thead input[type=checkbox]").GetAttribute("aria-label"));
        Assert.Equal("Zeile auswählen", cut.Find("tbody input[type=checkbox]").GetAttribute("aria-label"));
    }
}
