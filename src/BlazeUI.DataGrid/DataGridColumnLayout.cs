namespace BlazeUI.DataGrid;

/// <summary>
/// The grid's mutable, per-column layout state that sits parallel to the
/// declarative <c>&lt;DataGridColumn&gt;</c> registration. Order in the grid's
/// list is the single source of truth for display order; width, pin and
/// visibility are adjusted at runtime (resize, reorder, pin, hide) without
/// touching the child component API. Keyed back to a column by
/// <see cref="Key"/> for state persistence.
/// </summary>
/// <typeparam name="TItem">The row item type.</typeparam>
internal sealed class DataGridColumnLayout<TItem>
{
    public DataGridColumnLayout(IDataGridColumn<TItem> column)
    {
        Column = column;
        NaturalKey = column.Key ?? column.Title ?? string.Empty;
        Key = NaturalKey;
        Width = column.Width;
        Pinned = column.Pinned;
        Visible = true;
    }

    /// <summary>The declarative column this layout tracks.</summary>
    public IDataGridColumn<TItem> Column { get; set; }

    /// <summary>
    /// The raw key derived from the column (<c>Key ?? Title</c>). It is not
    /// guaranteed unique: two columns can share a title. <see cref="Key"/> is the
    /// de-duplicated version used everywhere identity matters.
    /// </summary>
    public string NaturalKey { get; }

    /// <summary>
    /// The stable, grid-unique key used for serialization, DOM addressing
    /// (<c>data-blaze-colkey</c>, resize targeting) and per-column filter lookups.
    /// Equal to <see cref="NaturalKey"/> unless another column shares it, in which
    /// case duplicates are deterministically suffixed (e.g. <c>Name#2</c>).
    /// </summary>
    public string Key { get; set; }

    /// <summary>The current explicit width in pixels, or <see langword="null"/> for auto.</summary>
    public double? Width { get; set; }

    /// <summary>Where the column is currently frozen.</summary>
    public DataGridPinPosition Pinned { get; set; }

    /// <summary>Whether the column is currently shown.</summary>
    public bool Visible { get; set; }

    /// <summary>Computed sticky offset (in px) applied while pinned; ignored when not pinned.</summary>
    public double StickyOffset { get; set; }

    /// <summary>Whether this is the pinned column adjacent to the scrolling area (draws the boundary shadow).</summary>
    public bool IsPinEdge { get; set; }
}
