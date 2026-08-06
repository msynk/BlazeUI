using Bunit;
using Xunit;

namespace BlazeUI.DataGrid.Tests;

/// <summary>
/// Tests for the async <c>ItemsProvider</c> data source: request round-trips
/// for paging/sorting/filtering, the exactly-one-source contract, cancellation,
/// the out-of-order response guard, and the loading/error/retry states.
/// </summary>
public sealed class DataGridProviderTests
{
    private sealed record Person(string Name, int Age);

    private static readonly Person[] People =
    [
        new("Bob", 30),
        new("Ada", 40),
        new("Cara", 20),
        new("Dan", 25),
        new("Eve", 35),
    ];

    // In-memory implementation of the provider contract that records every
    // request so tests can assert the round-trip.
    private sealed class FakeProvider
    {
        public List<DataGridRequest> Requests { get; } = [];

        public ValueTask<DataGridResult<Person>> LoadAsync(DataGridRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);

            IEnumerable<Person> query = People;
            if (!string.IsNullOrWhiteSpace(request.QuickFilter))
            {
                query = query.Where(p => p.Name.Contains(request.QuickFilter, StringComparison.OrdinalIgnoreCase));
            }

            var filtered = query.ToList();
            if (request.SortColumnKey is not null)
            {
                filtered = request.SortDescending
                    ? [.. filtered.OrderByDescending(p => p.Name, StringComparer.Ordinal)]
                    : [.. filtered.OrderBy(p => p.Name, StringComparer.Ordinal)];
            }

            var page = filtered.Skip(request.StartIndex).Take(request.Count).ToList();
            return ValueTask.FromResult(new DataGridResult<Person>(page, filtered.Count));
        }
    }

    // The grid installs a JS keyboard guard on first render, so it needs the Core
    // interop module; loose mode turns that import into a recorded no-op.
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<DataGrid<Person>> RenderGrid(
        BunitContext ctx,
        DataGridItemsProvider<Person> provider,
        int? pageSize = null,
        bool filterable = false,
        string? columnKey = null) =>
        ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.ItemsProvider, provider)
            .Add(g => g.PageSize, pageSize)
            .Add(g => g.Filterable, filterable)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Key, columnKey)
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

    private static string[] FirstColumn(IRenderedComponent<DataGrid<Person>> cut)
        => cut.FindAll("tbody tr td:first-child").Select(td => td.TextContent.Trim()).ToArray();

    [Fact]
    public void InitialLoad_RequestsFirstPage_AndRendersRows()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();

        var cut = RenderGrid(ctx, provider.LoadAsync, pageSize: 2);

        var request = Assert.Single(provider.Requests);
        Assert.Equal(0, request.StartIndex);
        Assert.Equal(2, request.Count);
        Assert.Null(request.SortColumnKey);
        Assert.Null(request.QuickFilter);

        Assert.Equal(new[] { "Bob", "Ada" }, FirstColumn(cut));
        Assert.Contains("Page 1 of 3", cut.Find(".blaze-grid__pageinfo").TextContent, StringComparison.Ordinal);
        // aria-rowcount includes the header row: 5 total + 1.
        Assert.Equal("6", cut.Find("table").GetAttribute("aria-rowcount"));
        Assert.Contains("5 items", cut.Find(".blaze-grid__status").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SetState_ChangingOnlyThePage_TriggersAProviderFetchForThatPage()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = RenderGrid(ctx, provider.LoadAsync, pageSize: 2);

        var initialRequests = provider.Requests.Count;

        // Restore a state that differs ONLY by page (same sort/filter/search). The
        // guard must still reload the provider for the new page's slice.
        var state = cut.Instance.GetState();
        var moved = new DataGridState
        {
            Columns = state.Columns,
            SortColumnKey = state.SortColumnKey,
            SortDescending = state.SortDescending,
            QuickFilter = state.QuickFilter,
            ColumnFilters = state.ColumnFilters,
            PageIndex = 1,
            PageSize = state.PageSize,
        };

        await cut.InvokeAsync(() => cut.Instance.SetStateAsync(moved));

        Assert.True(provider.Requests.Count > initialRequests);
        var request = provider.Requests[^1];
        Assert.Equal(2, request.StartIndex); // page 1 * pageSize 2
        Assert.Equal(new[] { "Cara", "Dan" }, FirstColumn(cut));
    }

    [Fact]
    public void AriaRowIndex_IsAbsolute_InProviderPaging()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = RenderGrid(ctx, provider.LoadAsync, pageSize: 2);

        // Page 1 data rows are aria-rowindex 2, 3 (header is 1).
        Assert.Equal("2", cut.FindAll("tbody tr")[0].GetAttribute("aria-rowindex"));

        // Page 2's first row is 4 (absolute), not restarting at 2 per page.
        cut.FindAll(".blaze-grid__pager button")[1].Click();
        Assert.Equal("4", cut.FindAll("tbody tr")[0].GetAttribute("aria-rowindex"));
    }

    [Fact]
    public void NextPage_RequestsTheNextSlice()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = RenderGrid(ctx, provider.LoadAsync, pageSize: 2);

        cut.FindAll(".blaze-grid__pager button")[1].Click();

        var request = provider.Requests[^1];
        Assert.Equal(2, request.StartIndex);
        Assert.Equal(2, request.Count);
        Assert.Equal(new[] { "Cara", "Dan" }, FirstColumn(cut));
        Assert.Contains("Page 2 of 3", cut.Find(".blaze-grid__pageinfo").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Sorting_SendsTheColumnKey_AndFlipsDirection()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = RenderGrid(ctx, provider.LoadAsync, pageSize: 3);

        cut.Find("thead th button").Click();
        var ascending = provider.Requests[^1];
        Assert.Equal("Name", ascending.SortColumnKey);
        Assert.False(ascending.SortDescending);
        Assert.Equal(new[] { "Ada", "Bob", "Cara" }, FirstColumn(cut));
        Assert.Equal("ascending", cut.Find("thead th").GetAttribute("aria-sort"));

        cut.Find("thead th button").Click();
        var descending = provider.Requests[^1];
        Assert.Equal("Name", descending.SortColumnKey);
        Assert.True(descending.SortDescending);
        Assert.Equal(new[] { "Eve", "Dan", "Cara" }, FirstColumn(cut));
        Assert.Equal("descending", cut.Find("thead th").GetAttribute("aria-sort"));
    }

    [Fact]
    public void ColumnKey_WinsOverTitle_AsTheSortKey()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = RenderGrid(ctx, provider.LoadAsync, columnKey: "name-key");

        cut.Find("thead th button").Click();

        Assert.Equal("name-key", provider.Requests[^1].SortColumnKey);
    }

    [Fact]
    public void QuickFilter_SendsTheTerm_AndResetsToFirstPage()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        // A tiny debounce keeps the test fast while still exercising the async path.
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.ItemsProvider, provider.LoadAsync)
            .Add(g => g.PageSize, 2)
            .Add(g => g.Filterable, true)
            .Add(g => g.FilterDebounceMs, 20)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        cut.FindAll(".blaze-grid__pager button")[1].Click(); // page 2
        cut.Find(".blaze-grid__toolbar input").Input("ada");

        // The provider reload is debounced, so wait for the filtered request.
        cut.WaitForAssertion(() =>
        {
            var request = provider.Requests[^1];
            Assert.Equal("ada", request.QuickFilter);
            Assert.Equal(0, request.StartIndex);
            Assert.Equal(new[] { "Ada" }, FirstColumn(cut));
        });
    }

    [Fact]
    public void QuickFilter_RapidTyping_CoalescesIntoOneProviderReload()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.ItemsProvider, provider.LoadAsync)
            .Add(g => g.Filterable, true)
            .Add(g => g.FilterDebounceMs, 40)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        var input = cut.Find(".blaze-grid__toolbar input");
        input.Input("a");
        input.Input("ad");
        input.Input("ada"); // three keystrokes inside the debounce window

        // Exactly one filtered reload should land (the last term wins), not three.
        cut.WaitForAssertion(() =>
            Assert.Single(provider.Requests, r => r.QuickFilter is not null));
        Assert.Equal("ada", provider.Requests.Last(r => r.QuickFilter is not null).QuickFilter);
    }

    [Fact]
    public void SettingBothItemsAndProvider_Throws()
    {
        using var ctx = CreateContext();
        var provider = new FakeProvider();

        // Both sources at once is genuinely ambiguous - the only error case.
        var ex = Assert.ThrowsAny<InvalidOperationException>(() => ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, People)
            .Add(g => g.ItemsProvider, provider.LoadAsync)));

        Assert.Contains("both", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SettingNeitherItemsNorProvider_RendersEmptyGrid()
    {
        using var ctx = CreateContext();

        // Backward-compatible behaviour: neither source set renders the empty
        // state, it does not throw.
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.EmptyText, "Nothing here")
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Contains("Nothing here", cut.Find("td.blaze-grid__empty").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll("tbody tr td:not(.blaze-grid__empty)"));
    }

    [Fact]
    public void NullItems_WithNoProvider_RendersEmptyGrid()
    {
        using var ctx = CreateContext();

        // Items == null with no provider is treated as an empty list.
        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.Items, (IReadOnlyList<Person>?)null)
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Contains("No data", cut.Find("td.blaze-grid__empty").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void PendingLoad_ShowsAriaBusy_AndAnnouncesLoading()
    {
        using var ctx = CreateContext();
        var tcs = new TaskCompletionSource<DataGridResult<Person>>();
        DataGridItemsProvider<Person> provider = (_, _) => new ValueTask<DataGridResult<Person>>(tcs.Task);

        var cut = RenderGrid(ctx, provider);

        Assert.Equal("true", cut.Find("table").GetAttribute("aria-busy"));
        Assert.Contains("Loading…", cut.Find(".blaze-grid__status").TextContent, StringComparison.Ordinal);
        Assert.Contains("Loading…", cut.Find("td.blaze-grid__empty").TextContent, StringComparison.Ordinal);

        tcs.SetResult(new DataGridResult<Person>(People, People.Length));

        cut.WaitForAssertion(() =>
        {
            Assert.False(cut.Find("table").HasAttribute("aria-busy"));
            Assert.Equal(5, cut.FindAll("tbody tr").Count);
            Assert.Contains("5 items", cut.Find(".blaze-grid__status").TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void FailedLoad_ShowsErrorState_AndRetryReloads()
    {
        using var ctx = CreateContext();
        var fail = true;
        DataGridItemsProvider<Person> provider = (_, _) => fail
            ? throw new InvalidOperationException("boom")
            : ValueTask.FromResult(new DataGridResult<Person>(People, People.Length));

        var cut = RenderGrid(ctx, provider);

        var error = cut.Find("td.blaze-grid__error");
        Assert.Contains("Failed to load data.", error.TextContent, StringComparison.Ordinal);
        Assert.Contains("Failed to load data.", cut.Find(".blaze-grid__status").TextContent, StringComparison.Ordinal);
        Assert.Contains("Retry", cut.Find(".blaze-grid__error button").TextContent, StringComparison.Ordinal);

        fail = false;
        cut.Find(".blaze-grid__error button").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll("td.blaze-grid__error"));
            Assert.Equal(5, cut.FindAll("tbody tr").Count);
        });
    }

    [Fact]
    public void ForeignCancellation_WithUncanceledGridToken_ShowsErrorState()
    {
        using var ctx = CreateContext();

        // A TaskCanceledException that is NOT the grid's own cancellation (e.g. an
        // HttpClient timeout) must surface the error state, not be swallowed.
        DataGridItemsProvider<Person> provider = (_, _) => throw new TaskCanceledException("http timeout");

        var cut = RenderGrid(ctx, provider);

        cut.WaitForAssertion(() =>
        {
            var error = cut.Find("td.blaze-grid__error");
            Assert.Contains("Failed to load data.", error.TextContent, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ProviderStrings_AreLocalizable_ViaParameters()
    {
        using var ctx = CreateContext();
        DataGridItemsProvider<Person> provider = (_, _) => throw new InvalidOperationException("boom");

        var cut = ctx.Render<DataGrid<Person>>(ps => ps
            .Add(g => g.ItemsProvider, provider)
            .Add(g => g.ErrorText, "Fehler beim Laden.")
            .Add(g => g.RetryText, "Erneut versuchen")
            .AddChildContent<DataGridColumn<Person, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Person, string>)(p => p.Name))));

        Assert.Contains("Fehler beim Laden.", cut.Find("td.blaze-grid__error").TextContent, StringComparison.Ordinal);
        Assert.Contains("Erneut versuchen", cut.Find(".blaze-grid__error button").TextContent, StringComparison.Ordinal);
    }

    // A non-record entity: reference equality by default, so selection would be
    // lost across a provider reload unless a SelectionComparer keys it.
    private sealed class Employee(int id, string name)
    {
        public int Id { get; } = id;

        public string Name { get; } = name;
    }

    private sealed class EmployeeByIdComparer : IEqualityComparer<Employee>
    {
        public bool Equals(Employee? x, Employee? y) => x?.Id == y?.Id;

        public int GetHashCode(Employee obj) => obj.Id;
    }

    [Fact]
    public void SelectionComparer_PreservesSelection_AcrossAProviderReload()
    {
        using var ctx = CreateContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        // Every call returns FRESH Employee instances (as a real server would),
        // so only the comparer can keep the selected row selected across reloads.
        DataGridItemsProvider<Employee> provider = (request, _) =>
        {
            var rows = new[] { new Employee(1, "Ada"), new Employee(2, "Bob"), new Employee(3, "Cara") };
            IEnumerable<Employee> query = rows;
            if (request.SortColumnKey is not null)
            {
                query = request.SortDescending
                    ? query.OrderByDescending(e => e.Name, StringComparer.Ordinal)
                    : query.OrderBy(e => e.Name, StringComparer.Ordinal);
            }

            var slice = query.Skip(request.StartIndex).Take(request.Count).ToList();
            return ValueTask.FromResult(new DataGridResult<Employee>(slice, rows.Length));
        };

        var cut = ctx.Render<DataGrid<Employee>>(ps => ps
            .Add(g => g.ItemsProvider, provider)
            .Add(g => g.SelectionMode, DataGridSelectionMode.Multiple)
            .Add(g => g.SelectionComparer, new EmployeeByIdComparer())
            .AddChildContent<DataGridColumn<Employee, string>>(c => c
                .Add(x => x.Title, "Name")
                .Add(x => x.Value, (Func<Employee, string>)(e => e.Name))));

        // Select the first row (Ada, Id 1).
        cut.FindAll("tbody input[type=checkbox]")[0].Change(true);
        Assert.Equal("true", cut.FindAll("tbody tr")[0].GetAttribute("aria-selected"));

        // Sorting triggers a provider reload returning new Employee instances.
        cut.Find("thead th button").Click();

        cut.WaitForAssertion(() =>
        {
            // Ada is still first after ascending sort and remains selected because
            // the comparer matches the new instance by Id.
            var adaRow = cut.FindAll("tbody tr").First(r => r.TextContent.Contains("Ada", StringComparison.Ordinal));
            Assert.Equal("true", adaRow.GetAttribute("aria-selected"));
        });
    }

    [Fact]
    public void NewRequest_CancelsThePreviousInFlightOne()
    {
        using var ctx = CreateContext();
        var pending = new List<(TaskCompletionSource<DataGridResult<Person>> Tcs, CancellationToken Token)>();
        DataGridItemsProvider<Person> provider = (_, token) =>
        {
            var tcs = new TaskCompletionSource<DataGridResult<Person>>();
            pending.Add((tcs, token));
            return new ValueTask<DataGridResult<Person>>(tcs.Task);
        };

        var cut = RenderGrid(ctx, provider);
        cut.Find("thead th button").Click(); // sort while the initial load is still in flight

        Assert.Equal(2, pending.Count);
        Assert.True(pending[0].Token.IsCancellationRequested);
        Assert.False(pending[1].Token.IsCancellationRequested);
    }

    [Fact]
    public void StaleResponse_IsIgnored_WhenANewerOneAlreadyLanded()
    {
        using var ctx = CreateContext();
        var pending = new List<TaskCompletionSource<DataGridResult<Person>>>();
        DataGridItemsProvider<Person> provider = (_, _) =>
        {
            var tcs = new TaskCompletionSource<DataGridResult<Person>>();
            pending.Add(tcs);
            return new ValueTask<DataGridResult<Person>>(tcs.Task);
        };

        var cut = RenderGrid(ctx, provider);
        cut.Find("thead th button").Click(); // supersedes the initial load
        Assert.Equal(2, pending.Count);

        // The newer (sorted) response lands first…
        pending[1].SetResult(new DataGridResult<Person>([new Person("Newest", 1)], 1));
        cut.WaitForAssertion(() => Assert.Equal(new[] { "Newest" }, FirstColumn(cut)));

        // …then the stale response arrives and must not overwrite it.
        pending[0].SetResult(new DataGridResult<Person>([new Person("Stale", 2)], 1));
        cut.WaitForAssertion(() => Assert.Equal(new[] { "Newest" }, FirstColumn(cut)));
        Assert.Equal(new[] { "Newest" }, FirstColumn(cut));
    }
}
