namespace BlazeUI.Components;

/// <inheritdoc cref="IToastService" />
internal sealed class ToastService : IToastService, IDisposable
{
    private readonly object _gate = new();
    private readonly List<Toast> _toasts = [];
    private readonly Dictionary<int, CancellationTokenSource> _timers = [];
    private int _maxVisible = 5;
    private bool _paused;
    private bool _disposed;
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

    public IReadOnlyList<Toast> Visible
    {
        get
        {
            lock (_gate)
            {
                return _toasts.Take(_maxVisible).ToArray();
            }
        }
    }

    public int MaxVisible
    {
        get
        {
            lock (_gate)
            {
                return _maxVisible;
            }
        }
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);

            lock (_gate)
            {
                if (_maxVisible == value)
                {
                    return;
                }

                _maxVisible = value;
                SyncTimers();
            }

            Changed?.Invoke();
        }
    }

    public event Action? Changed;

    public void Show(string message, ToastVariant variant = ToastVariant.Info, int durationMs = 4000)
    {
        ArgumentNullException.ThrowIfNull(message);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var toast = new Toast(++_nextId, message, variant, durationMs);
            _toasts.Add(toast);
            SyncTimers();
        }

        Changed?.Invoke();
    }

    public void Dismiss(int id)
    {
        bool removed;
        CancellationTokenSource? timer;
        lock (_gate)
        {
            removed = _toasts.RemoveAll(t => t.Id == id) > 0;
            _timers.Remove(id, out timer);
            if (removed)
            {
                // A queued toast may just have entered the visible window; its
                // auto-dismiss countdown starts now, not when it was queued.
                SyncTimers();
            }
        }

        timer?.Cancel();
        timer?.Dispose();

        if (removed)
        {
            Changed?.Invoke();
        }
    }

    public void PauseTimers()
    {
        List<CancellationTokenSource> timers;
        lock (_gate)
        {
            _paused = true;
            timers = [.. _timers.Values];
            _timers.Clear();
        }

        foreach (var timer in timers)
        {
            timer.Cancel();
            timer.Dispose();
        }
    }

    public void ResumeTimers()
    {
        lock (_gate)
        {
            if (!_paused || _disposed)
            {
                return;
            }

            _paused = false;
            SyncTimers();
        }
    }

    public void Dispose()
    {
        List<CancellationTokenSource> timers;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            timers = [.. _timers.Values];
            _timers.Clear();
        }

        foreach (var timer in timers)
        {
            timer.Cancel();
            timer.Dispose();
        }
    }

    // Must be called while holding the gate. Ensures every visible toast with a
    // duration has a running auto-dismiss timer while queued (hidden) toasts
    // have none, so a toast's countdown only starts once it is actually shown
    // and queued toasts never expire before the user could see them.
    private void SyncTimers()
    {
        if (_paused || _disposed)
        {
            return;
        }

        for (var i = 0; i < _toasts.Count; i++)
        {
            var toast = _toasts[i];
            if (i < _maxVisible)
            {
                if (toast.DurationMs > 0 && !_timers.ContainsKey(toast.Id))
                {
                    StartTimer(toast);
                }
            }
            else if (_timers.Remove(toast.Id, out var timer))
            {
                // The toast slid back out of the visible window (MaxVisible
                // shrank); it gets its full duration again once re-shown.
                timer.Cancel();
                timer.Dispose();
            }
        }
    }

    // Must be called while holding the gate.
    private void StartTimer(Toast toast)
    {
        var cts = new CancellationTokenSource();
        _timers[toast.Id] = cts;
        _ = DismissAfterAsync(toast.Id, toast.DurationMs, cts, cts.Token);
    }

    private async Task DismissAfterAsync(int id, int durationMs, CancellationTokenSource cts, CancellationToken token)
    {
        try
        {
            await Task.Delay(durationMs, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Cancelled by manual dismiss, pause, or disposal; the canceller owns cleanup.
            return;
        }

        var owned = false;
        lock (_gate)
        {
            // Only fire if this timer is still the current one for the toast.
            if (_timers.TryGetValue(id, out var current) && ReferenceEquals(current, cts))
            {
                _timers.Remove(id);
                owned = true;
            }
        }

        if (owned)
        {
            cts.Dispose();
            Dismiss(id);
        }
    }
}
