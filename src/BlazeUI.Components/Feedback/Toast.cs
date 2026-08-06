namespace BlazeUI.Components;

/// <summary>The semantic style of a <see cref="Toast"/>.</summary>
public enum ToastVariant
{
    /// <summary>Neutral/informational. The default.</summary>
    Info,

    /// <summary>Positive confirmation.</summary>
    Success,

    /// <summary>Cautionary.</summary>
    Warning,

    /// <summary>Error.</summary>
    Danger,
}

/// <summary>A transient notification shown by the <see cref="ToastHost"/>.</summary>
/// <param name="Id">A unique, monotonically increasing identifier.</param>
/// <param name="Message">The text to display.</param>
/// <param name="Variant">The semantic style.</param>
/// <param name="DurationMs">Auto-dismiss delay in ms; <c>0</c> keeps the toast until dismissed.</param>
public sealed record Toast(int Id, string Message, ToastVariant Variant, int DurationMs);
