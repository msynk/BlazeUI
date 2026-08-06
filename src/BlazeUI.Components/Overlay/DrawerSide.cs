namespace BlazeUI.Components;

/// <summary>
/// The edge a <see cref="Drawer"/> is anchored to. <see cref="Start"/> and
/// <see cref="End"/> are logical (RTL-aware) via CSS logical properties: under
/// <c>direction: rtl</c> <see cref="Start"/> resolves to the right edge and
/// <see cref="End"/> to the left. <see cref="Top"/> and <see cref="Bottom"/> are
/// physical.
/// </summary>
public enum DrawerSide
{
    /// <summary>The inline-start edge (left in LTR, right in RTL).</summary>
    Start,

    /// <summary>The inline-end edge (right in LTR, left in RTL).</summary>
    End,

    /// <summary>The top edge.</summary>
    Top,

    /// <summary>The bottom edge.</summary>
    Bottom,
}

/// <summary>Maps <see cref="DrawerSide"/> to the modifier token used in the drawer's CSS class.</summary>
internal static class DrawerSideExtensions
{
    public static string ToToken(this DrawerSide side) => side switch
    {
        DrawerSide.End => "end",
        DrawerSide.Top => "top",
        DrawerSide.Bottom => "bottom",
        _ => "start",
    };
}
