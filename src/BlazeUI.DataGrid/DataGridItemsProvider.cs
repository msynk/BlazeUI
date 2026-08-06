namespace BlazeUI.DataGrid;

/// <summary>
/// Loads one slice of rows for a <see cref="DataGrid{TItem}"/> on demand
/// (server-style paging, sorting and filtering). Assign it to
/// <c>DataGrid.ItemsProvider</c> as the alternative to the in-memory
/// <c>Items</c> parameter; the grid calls it whenever the page, sort or quick
/// filter changes and cancels superseded requests through
/// <paramref name="cancellationToken"/>.
/// </summary>
/// <typeparam name="TItem">The row item type.</typeparam>
/// <param name="request">The slice, sort and filter being requested.</param>
/// <param name="cancellationToken">Canceled when a newer request supersedes this one.</param>
public delegate ValueTask<DataGridResult<TItem>> DataGridItemsProvider<TItem>(DataGridRequest request, CancellationToken cancellationToken);

/// <summary>
/// Describes the slice of data a <see cref="DataGrid{TItem}"/> asks a
/// <see cref="DataGridItemsProvider{TItem}"/> for.
/// </summary>
/// <param name="StartIndex">The zero-based index of the first row requested.</param>
/// <param name="Count">The maximum number of rows requested.</param>
/// <param name="SortColumnKey">
/// The <c>Key</c> of the column to sort by (defaults to the column's
/// <c>Title</c>), or <see langword="null"/> when unsorted.
/// </param>
/// <param name="SortDescending">Whether the sort is descending.</param>
/// <param name="QuickFilter">The current quick-filter text, or <see langword="null"/> when empty.</param>
public sealed record DataGridRequest(int StartIndex, int Count, string? SortColumnKey, bool SortDescending, string? QuickFilter);

/// <summary>
/// The rows returned by a <see cref="DataGridItemsProvider{TItem}"/>.
/// </summary>
/// <typeparam name="TItem">The row item type.</typeparam>
/// <param name="Items">The rows for the requested slice.</param>
/// <param name="TotalCount">The total number of rows after filtering (across all pages).</param>
public sealed record DataGridResult<TItem>(IReadOnlyList<TItem> Items, int TotalCount);
