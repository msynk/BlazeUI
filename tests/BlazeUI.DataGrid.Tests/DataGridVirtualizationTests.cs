using Bunit;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

/// <summary>
/// Tests for virtualization: rows render through Blazor's built-in
/// <c>&lt;Virtualize&gt;</c>, the pager hides, the scroll viewport gets its
/// height variable, sorting/filtering still operate on the full list, and the
/// provider overload re-queries on sort changes.
/// </summary>
public sealed class DataGridVirtualizationTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
        [.. Enumerable.Range(1, 50).Select(i => new Person($"Person {i:D2}", 20 + (i % 40)))];

    // Virtualize talks to its JS scroll observer during OnAfterRender; loose
    // mode turns that into a no-op stub.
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
                .Add(g => g.Virtualize, true)
                .AddChildContent<DataGridColumn<Person, string>>(c => c
                    .Add(x => x.Title, "Name")
                    .Add(x => x.Value, (Func<Person, string>)(p => p.Name)));
            configure?.Invoke(ps);
        });

    [Fact]
    public void Virtualize_RendersTheVirtualizeComponent()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var virtualize = cut.FindComponent<Virtualize<Person>>();
        Assert.Equal(People.Length, virtualize.Instance.Items!.Count);
        Assert.Equal(40f, virtualize.Instance.ItemSize);
    }

    [Fact]
    public void Virtualize_HidesThePager_EvenWithPageSizeSet()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.PageSize, 5));

        Assert.Empty(cut.FindAll("nav.blaze-grid__pager"));
        // All filtered rows are handed to Virtualize; PageSize is ignored.
        Assert.Equal(People.Length, cut.FindComponent<Virtualize<Person>>().Instance.Items!.Count);
    }

    [Fact]
    public void Virtualize_ConstrainsTheViewport_ToTheDefaultHeight()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx);

        var style = cut.Find(".blaze-datagrid__scroll").GetAttribute("style");
        Assert.Contains("--blaze-datagrid-viewport-height: 24rem", style, StringComparison.Ordinal);
    }

    [Fact]
    public void MaxHeight_OverridesTheDefaultViewportHeight()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.MaxHeight, "30rem"));

        var style = cut.Find(".blaze-datagrid__scroll").GetAttribute("style");
        Assert.Contains("--blaze-datagrid-viewport-height: 30rem", style, StringComparison.Ordinal);
    }

    [Fact]
    public void WithoutVirtualize_TheViewportIsUnconstrained()
    {
        using var ctx = CreateContext();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Null(cut.Find(".blaze-datagrid__scroll").GetAttribute("style"));
    }

    [Fact]
    public void Virtualize_SortAndQuickFilter_OperateOnTheFullList()
    {
        using var ctx = CreateContext();
        var cut = RenderGrid(ctx, ps => ps.Add(g => g.Filterable, true));

        cut.Find(".blaze-grid__toolbar input").Input("Person 07");
        var filtered = cut.FindComponent<Virtualize<Person>>().Instance.Items!;
        Assert.Equal("Person 07", Assert.Single(filtered).Name);

        cut.Find(".blaze-grid__toolbar input").Input("");
        cut.Find("thead th button").Click(); // sort ascending, then flip to descending
        cut.Find("thead th button").Click();

        var sorted = cut.FindComponent<Virtualize<Person>>().Instance.Items!;
        Assert.Equal("Person 50", sorted.First().Name);
    }

    [Fact]
    public void VirtualizeWithProvider_UsesTheProviderOverload_AndRefreshesOnSort()
    {
        using var ctx = CreateContext();
        var requests = new List<DataGridRequest>();
        DataGridItemsProvider<Person> provider = (request, _) =>
        {
            requests.Add(request);
            var slice = People.Skip(request.StartIndex).Take(request.Count).ToList();
            return ValueTask.FromResult(new DataGridResult<Person>(slice, People.Length));
        };

        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.ItemsProvider, provider)
            .Add(g => g.Virtualize, true)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        // The grid wires the DataGrid provider into Virtualize's own overload.
        var virtualize = cut.FindComponent<Virtualize<Person>>();
        Assert.NotNull(virtualize.Instance.ItemsProvider);
        Assert.Null(virtualize.Instance.Items);

        // A sort change re-queries the provider through RefreshDataAsync.
        cut.Find("thead th button").Click();
        cut.WaitForAssertion(() =>
            Assert.Contains(requests, r => r.SortColumnKey == "Name" && !r.SortDescending));
    }
}
