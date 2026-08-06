using BlazeUI.Core.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazeUI.Core.Dismiss;

/// <inheritdoc cref="IOutsideClickDetector" />
internal sealed class OutsideClickDetector : IOutsideClickDetector, IAsyncDisposable, IDisposable
{
    /// <summary>
    /// JS-invokable adapter: the <see cref="JSInvokableAttribute"/> entry point
    /// lives here so listener components only implement the plain
    /// <see cref="IOutsideClickListener"/> interface.
    /// </summary>
    internal sealed class Relay
    {
        private readonly IOutsideClickListener _listener;

        public Relay(IOutsideClickListener listener) => _listener = listener;

        [JSInvokable]
        public Task OnOutsidePointerDownAsync() => _listener.OnOutsidePointerDownAsync();
    }

    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;
    // One DotNetObjectReference per active watch, keyed by the JS handle; the
    // reference must stay alive for as long as JS may call back through it.
    private readonly Dictionary<long, DotNetObjectReference<Relay>> _relays = [];

    public OutsideClickDetector(IJSRuntime js) => _js = js;

    public async ValueTask<long> WatchAsync(IOutsideClickListener listener, params ElementReference[] elements)
    {
        ArgumentNullException.ThrowIfNull(listener);

        var relay = DotNetObjectReference.Create(new Relay(listener));
        try
        {
            var module = await GetModuleAsync().ConfigureAwait(false);
            var handle = await module.InvokeAsync<long>("onOutsideClick", elements, relay).ConfigureAwait(false);
            if (handle != 0)
            {
                _relays[handle] = relay;
                return handle;
            }

            relay.Dispose();
            return 0;
        }
        catch (Exception ex) when (FocusManager.IsInteropUnavailable(ex))
        {
            relay.Dispose();
            return 0;
        }
    }

    public async ValueTask StopAsync(long handle)
    {
        if (handle == 0)
        {
            return;
        }

        if (_relays.Remove(handle, out var relay))
        {
            relay.Dispose();
        }

        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("offOutsideClick", handle).ConfigureAwait(false);
        }
        catch (Exception ex) when (FocusManager.IsInteropUnavailable(ex))
        {
        }
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync()
        => _module ??= await _js.InvokeAsync<IJSObjectReference>(
            "import", "./_content/BlazeUI.Core/blazeui-core.js").ConfigureAwait(false);

    public async ValueTask DisposeAsync()
    {
        ReleaseRelays();

        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (FocusManager.IsInteropUnavailable(ex) || ex is JSException)
            {
            }
        }
    }

    // Sync disposal path: the JS module reference cannot be disposed
    // synchronously; the browser side is released with the circuit/page.
    public void Dispose() => ReleaseRelays();

    private void ReleaseRelays()
    {
        foreach (var relay in _relays.Values)
        {
            relay.Dispose();
        }

        _relays.Clear();
    }
}
