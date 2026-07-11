namespace BlazeUI.Components;

/// <inheritdoc cref="IToastService" />
internal sealed class ToastService : IToastService
{
    private readonly object _gate = new();
    private readonly List<Toast> _toasts = [];
    private int _nextId;

    public IReadOnlyList<Toast> Toasts
    {
        get
        {
            lock (_gate)
            {
                return _toasts.ToArray();
            }
        }
    }

    public event Action? Changed;

    public void Show(string message, ToastVariant variant = ToastVariant.Info, int durationMs = 4000)
    {
        ArgumentNullException.ThrowIfNull(message);

        int id;
        lock (_gate)
        {
            id = ++_nextId;
            _toasts.Add(new Toast(id, message, variant));
        }

        Changed?.Invoke();

        if (durationMs > 0)
        {
            _ = DismissAfterAsync(id, durationMs);
        }
    }

    public void Dismiss(int id)
    {
        bool removed;
        lock (_gate)
        {
            removed = _toasts.RemoveAll(t => t.Id == id) > 0;
        }

        if (removed)
        {
            Changed?.Invoke();
        }
    }

    private async Task DismissAfterAsync(int id, int durationMs)
    {
        await Task.Delay(durationMs).ConfigureAwait(false);
        Dismiss(id);
    }
}
