using Microsoft.AspNetCore.Components;

namespace BlazeUI.DataGrid;

/// <summary>
/// The non-generic-over-value contract a column exposes to its parent
/// <see cref="DataGrid{TItem}"/>, so the grid can render and sort by any column
/// without knowing each column's value type.
/// </summary>
/// <typeparam name="TItem">The row item type.</typeparam>
public interface IDataGridColumn<TItem>
{
    /// <summary>The column header text.</summary>
    string? Title { get; }

    /// <summary>
    /// The stable identifier sent to a <see cref="DataGridItemsProvider{TItem}"/>
    /// as <see cref="DataGridRequest.SortColumnKey"/>. Defaults to <see cref="Title"/>.
    /// </summary>
    string? Key { get; }

    /// <summary>Whether the column can be sorted by clicking its header.</summary>
    bool Sortable { get; }

    /// <summary>Whether the column may be resized by the user. Defaults to <see langword="false"/>.</summary>
    bool Resizable => false;

    /// <summary>Whether the column may be reordered by the user. Defaults to <see langword="false"/>.</summary>
    bool Reorderable => false;

    /// <summary>Whether the column offers an Excel-like value filter menu. Defaults to <see langword="false"/>.</summary>
    bool Filterable => false;

    /// <summary>Where the column is initially frozen. Defaults to <see cref="DataGridPinPosition.None"/>.</summary>
    DataGridPinPosition Pinned => DataGridPinPosition.None;

    /// <summary>The minimum width in pixels the column may be resized to, or <see langword="null"/> for the grid default.</summary>
    double? MinWidth => null;

    /// <summary>The initial explicit width in pixels, or <see langword="null"/> for auto.</summary>
    double? Width => null;

    /// <summary>Renders the cell for a given row.</summary>
    RenderFragment Render(TItem item);

    /// <summary>The plain-text value of the cell, used for quick-filter matching.</summary>
    string? GetText(TItem item);

    /// <summary>Compares two rows by this column's value (for sorting).</summary>
    int Compare(TItem x, TItem y);
}
