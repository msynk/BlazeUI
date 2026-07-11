namespace BlazeUI.Components;

/// <summary>
/// The visual emphasis of a <see cref="Button"/>.
/// </summary>
public enum ButtonVariant
{
    /// <summary>High-emphasis, filled with the accent color. The default.</summary>
    Primary,

    /// <summary>Medium-emphasis, filled with a neutral surface.</summary>
    Secondary,

    /// <summary>Low-emphasis, bordered with a transparent background.</summary>
    Outline,

    /// <summary>Lowest-emphasis, no border or fill until hovered.</summary>
    Ghost,

    /// <summary>Destructive action, filled with the danger color.</summary>
    Destructive,
}
