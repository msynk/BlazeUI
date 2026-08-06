using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlazeUI.DataGrid;

/// <summary>
/// A serializable snapshot of a single column's runtime layout within a
/// <see cref="DataGridState"/>: its position (by list order), width, visibility
/// and pin. Columns are matched back to the grid by <see cref="Key"/>; unknown
/// keys are ignored when the state is applied.
/// </summary>
/// <param name="Key">The column's stable <see cref="IDataGridColumn{TItem}.Key"/>.</param>
/// <param name="Width">The explicit pixel width, or <see langword="null"/> for auto.</param>
/// <param name="Visible">Whether the column is shown.</param>
/// <param name="Pinned">Where the column is frozen.</param>
public sealed record DataGridColumnState(
    string Key,
    double? Width,
    bool Visible,
    DataGridPinPosition Pinned);

/// <summary>
/// A serializable, round-trippable snapshot of a <see cref="DataGrid{TItem}"/>'s
/// user-adjustable view: column order/width/visibility/pin, the active sort, the
/// quick-filter text, the per-column value filters, and paging. Persist it with
/// <see cref="DataGrid{TItem}.GetState"/> and restore it with
/// <see cref="DataGrid{TItem}.SetStateAsync"/>; where you keep it (localStorage,
/// a database, the URL) is the app's responsibility. Serialize it with
/// <see cref="DataGridStateJsonContext"/> for AOT-safe, lossless JSON.
/// </summary>
public sealed record DataGridState
{
    /// <summary>The columns in display order, each with its width, visibility and pin.</summary>
    public IReadOnlyList<DataGridColumnState> Columns { get; init; } = [];

    /// <summary>The <see cref="IDataGridColumn{TItem}.Key"/> of the sorted column, or <see langword="null"/> when unsorted.</summary>
    public string? SortColumnKey { get; init; }

    /// <summary>Whether the sort is descending.</summary>
    public bool SortDescending { get; init; }

    /// <summary>The quick-filter text, or <see langword="null"/> when empty.</summary>
    public string? QuickFilter { get; init; }

    /// <summary>
    /// The active per-column value filters, keyed by column key; the value is the
    /// set of cell texts kept for that column. Absent keys are unfiltered.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> ColumnFilters { get; init; }
        = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

    /// <summary>The zero-based page index.</summary>
    public int PageIndex { get; init; }

    /// <summary>The page size in effect, or <see langword="null"/> when paging is off.</summary>
    public int? PageSize { get; init; }

    /// <summary>Serializes this state to JSON using the AOT-safe source-generated context.</summary>
    /// <returns>The JSON representation.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, DataGridStateJsonContext.Default.DataGridState);

    /// <summary>Deserializes a <see cref="DataGridState"/> from JSON produced by <see cref="ToJson"/>.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The parsed state, or <see langword="null"/> when <paramref name="json"/> is JSON <c>null</c>.</returns>
    public static DataGridState? FromJson(string json)
        => JsonSerializer.Deserialize(json, DataGridStateJsonContext.Default.DataGridState);
}

/// <summary>
/// Source-generated, AOT-safe <see cref="System.Text.Json"/> context for
/// <see cref="DataGridState"/> so it round-trips losslessly without reflection.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(DataGridState))]
public sealed partial class DataGridStateJsonContext : JsonSerializerContext;
