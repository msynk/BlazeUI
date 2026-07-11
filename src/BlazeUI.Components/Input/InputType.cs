namespace BlazeUI.Components;

/// <summary>
/// Maps to the native HTML <c>&lt;input type&gt;</c> attribute for a text-like input.
/// </summary>
public enum InputType
{
    /// <summary>Plain text. The default.</summary>
    Text,

    /// <summary>Email address.</summary>
    Email,

    /// <summary>Masked password.</summary>
    Password,

    /// <summary>Numeric.</summary>
    Number,

    /// <summary>Search field.</summary>
    Search,

    /// <summary>Telephone number.</summary>
    Tel,

    /// <summary>URL.</summary>
    Url,
}
