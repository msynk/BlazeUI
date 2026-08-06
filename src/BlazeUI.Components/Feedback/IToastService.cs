namespace BlazeUI.Components;

/// <summary>
/// Shows transient toast notifications. Inject it anywhere and call
/// <see cref="Show"/> (or the <c>Info</c>/<c>Success</c>/<c>Warning</c>/<c>Danger</c>
/// convenience methods); a single <see cref="ToastHost"/> renders them.
/// Registered as a scoped service by <c>AddBlazeUIComponents</c>.
/// </summary>
public interface IToastService
{
    /// <summary>Every live toast (visible first, then queued), oldest first.</summary>
    IReadOnlyList<Toast> Toasts { get; }

    /// <summary>The toasts currently shown, oldest first (at most <see cref="MaxVisible"/>).</summary>
    IReadOnlyList<Toast> Visible { get; }

    /// <summary>
    /// Maximum number of toasts shown at once; extras queue and appear as older
    /// ones dismiss. A queued toast's auto-dismiss countdown only starts once it
    /// becomes visible. Defaults to 5; <see cref="ToastHost"/> keeps it in sync
    /// with its own <c>MaxVisible</c> parameter.
    /// </summary>
    int MaxVisible { get; set; }

    /// <summary>Raised whenever the set of toasts changes.</summary>
    event Action? Changed;

    /// <summary>
    /// Shows a toast.
    /// </summary>
    /// <param name="message">The text to display.</param>
    /// <param name="variant">The semantic style.</param>
    /// <param name="durationMs">Auto-dismiss delay in ms; <c>0</c> keeps it until dismissed.</param>
    void Show(string message, ToastVariant variant = ToastVariant.Info, int durationMs = 4000);

    /// <summary>Dismisses a toast by id (cancelling its pending auto-dismiss timer).</summary>
    void Dismiss(int id);

    /// <summary>
    /// Suspends all auto-dismiss timers, e.g. while the pointer is over the
    /// toast region.
    /// </summary>
    void PauseTimers();

    /// <summary>
    /// Resumes auto-dismissal after <see cref="PauseTimers"/>. Each pending
    /// toast gets its full duration again (timers restart; they do not resume
    /// mid-countdown).
    /// </summary>
    void ResumeTimers();
}

/// <summary>Convenience helpers for <see cref="IToastService"/>.</summary>
public static class ToastServiceExtensions
{
    /// <summary>Shows an informational toast.</summary>
    public static void Info(this IToastService toasts, string message) => toasts.Show(message, ToastVariant.Info);

    /// <summary>Shows a success toast.</summary>
    public static void Success(this IToastService toasts, string message) => toasts.Show(message, ToastVariant.Success);

    /// <summary>Shows a warning toast.</summary>
    public static void Warning(this IToastService toasts, string message) => toasts.Show(message, ToastVariant.Warning);

    /// <summary>Shows an error toast.</summary>
    public static void Danger(this IToastService toasts, string message) => toasts.Show(message, ToastVariant.Danger);
}
