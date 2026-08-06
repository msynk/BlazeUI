namespace BlazeUI.DataGrid;

/// <summary>
/// Where a <see cref="DataGrid{TItem}"/> column is frozen (pinned) so it stays
/// visible while the grid scrolls horizontally.
/// </summary>
public enum DataGridPinPosition
{
    /// <summary>The column scrolls with the rest of the grid (not pinned).</summary>
    None,

    /// <summary>The column is frozen to the leading (left) edge.</summary>
    Left,

    /// <summary>The column is frozen to the trailing (right) edge.</summary>
    Right,
}
