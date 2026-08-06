namespace BlazeUI.DataGrid;

/// <summary>
/// Describes a column move raised by <see cref="DataGrid{TItem}.OnColumnReordered"/>.
/// </summary>
/// <param name="ColumnKey">The <see cref="IDataGridColumn{TItem}.Key"/> of the moved column.</param>
/// <param name="OldIndex">The column's previous position in display order.</param>
/// <param name="NewIndex">The column's new position in display order.</param>
public sealed record DataGridColumnReordered(string ColumnKey, int OldIndex, int NewIndex);
