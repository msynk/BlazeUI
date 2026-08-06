using Microsoft.AspNetCore.Components;

namespace BlazeUI.Forms;

/// <summary>
/// The per-row context passed to a <see cref="BlazeFieldArray{TItem}"/> child
/// template. Carries the row's item, its position and a stable identity that
/// survives reordering and removal, plus a callback to remove the row.
/// </summary>
/// <typeparam name="TItem">The element type of the bound list.</typeparam>
public sealed class FieldArrayRow<TItem>
{
    internal FieldArrayRow(Guid id, TItem item, int index, bool canRemove, EventCallback remove)
    {
        Id = id;
        Item = item;
        Index = index;
        CanRemove = canRemove;
        Remove = remove;
    }

    /// <summary>The stable identity of this row (use for <c>@key</c> if you re-render items yourself).</summary>
    public Guid Id { get; }

    /// <summary>The bound item for this row.</summary>
    public TItem Item { get; }

    /// <summary>The 0-based position of this row.</summary>
    public int Index { get; }

    /// <summary>Whether the row may be removed (respects <c>MinItems</c>).</summary>
    public bool CanRemove { get; }

    /// <summary>Removes this row from the bound list.</summary>
    public EventCallback Remove { get; }
}
