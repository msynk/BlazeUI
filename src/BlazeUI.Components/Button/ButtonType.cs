namespace BlazeUI.Components;

/// <summary>
/// Maps to the native HTML <c>&lt;button type&gt;</c> attribute.
/// </summary>
public enum ButtonType
{
    /// <summary>A plain button (default) - does not submit a form.</summary>
    Button,

    /// <summary>Submits the enclosing form.</summary>
    Submit,

    /// <summary>Resets the enclosing form.</summary>
    Reset,
}
