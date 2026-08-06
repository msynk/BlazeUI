using System.Diagnostics.CodeAnalysis;

namespace BlazeUI.DataGrid;

/// <summary>
/// How rows of a <see cref="DataGrid{TItem}"/> can be selected.
/// </summary>
public enum DataGridSelectionMode
{
    /// <summary>Rows cannot be selected.</summary>
    None,

    /// <summary>At most one row is selected; clicking a row (or Enter/Space on it) toggles it.</summary>
    [SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "\"Single\" is the established UI term for one-row selection; no numeric type is implied.")]
    Single,

    /// <summary>Any number of rows can be selected through a leading checkbox column.</summary>
    Multiple,
}
