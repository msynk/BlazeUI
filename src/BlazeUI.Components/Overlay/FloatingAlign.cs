namespace BlazeUI.Components;

/// <summary>
/// How a floating element is aligned along the edge of its anchor: at the
/// start edge, centered, or at the end edge. The Core positioner shifts the
/// element along this axis to keep it inside the viewport.
/// </summary>
public enum FloatingAlign
{
    /// <summary>Aligned with the start edge of the anchor.</summary>
    Start,

    /// <summary>Centered on the anchor.</summary>
    Center,

    /// <summary>Aligned with the end edge of the anchor.</summary>
    End,
}

/// <summary>Maps <see cref="FloatingAlign"/> to the token the Core positioning interop expects.</summary>
internal static class FloatingAlignExtensions
{
    public static string ToToken(this FloatingAlign align) => align switch
    {
        FloatingAlign.Start => "start",
        FloatingAlign.End => "end",
        _ => "center",
    };
}
