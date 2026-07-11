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

    /// <summary>Whether the column can be sorted by clicking its header.</summary>
    bool Sortable { get; }

    /// <summary>Renders the cell for a given row.</summary>
    RenderFragment Render(TItem item);

    /// <summary>The plain-text value of the cell, used for quick-filter matching.</summary>
    string? GetText(TItem item);

    /// <summary>Compares two rows by this column's value (for sorting).</summary>
    int Compare(TItem x, TItem y);
}
