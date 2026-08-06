namespace BlazeUI.Components;

/// <summary>
/// The preferred side of the anchor on which a floating element (tooltip,
/// popover, menu) is placed. The Core positioner flips to the opposite side
/// when the preferred one would overflow the viewport.
/// </summary>
public enum FloatingSide
{
    /// <summary>Above the anchor.</summary>
    Top,

    /// <summary>Below the anchor.</summary>
    Bottom,

    /// <summary>To the left of the anchor.</summary>
    Left,

    /// <summary>To the right of the anchor.</summary>
    Right,
}

/// <summary>Maps <see cref="FloatingSide"/> to the token the Core positioning interop expects.</summary>
internal static class FloatingSideExtensions
{
    public static string ToToken(this FloatingSide side) => side switch
    {
        FloatingSide.Top => "top",
        FloatingSide.Left => "left",
        FloatingSide.Right => "right",
        _ => "bottom",
    };
}
