namespace BlazeUI.Components;

/// <summary>
/// Shows transient toast notifications. Inject it anywhere and call
/// <see cref="Show"/> (or the <c>Info</c>/<c>Success</c>/<c>Warning</c>/<c>Danger</c>
/// convenience methods); a single <see cref="ToastHost"/> renders them.
/// Registered as a scoped service by <c>AddBlazeUIComponents</c>.
/// </summary>
public interface IToastService
{
    /// <summary>The currently visible toasts, oldest first.</summary>
    IReadOnlyList<Toast> Toasts { get; }

    /// <summary>Raised whenever the set of toasts changes.</summary>
    event Action? Changed;

    /// <summary>
    /// Shows a toast.
    /// </summary>
    /// <param name="message">The text to display.</param>
    /// <param name="variant">The semantic style.</param>
    /// <param name="durationMs">Auto-dismiss delay in ms; <c>0</c> keeps it until dismissed.</param>
    void Show(string message, ToastVariant variant = ToastVariant.Info, int durationMs = 4000);

    /// <summary>Dismisses a toast by id.</summary>
    void Dismiss(int id);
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
