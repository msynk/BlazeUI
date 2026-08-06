using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazeUI.Core.Focus;

/// <inheritdoc cref="IFocusManager" />
internal sealed class FocusManager : IFocusManager, IAsyncDisposable, IDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;

    public FocusManager(IJSRuntime js) => _js = js;

    public async ValueTask<long> TrapAsync(ElementReference container)
    {
        try
        {
            var module = await GetModuleAsync().ConfigureAwait(false);
            return await module.InvokeAsync<long>("activateFocusTrap", container).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsInteropUnavailable(ex))
        {
            return 0;
        }
    }

    public async ValueTask ReleaseAsync(long trapId)
    {
        if (trapId == 0 || _module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("deactivateFocusTrap", trapId).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsInteropUnavailable(ex))
        {
        }
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync()
        => _module ??= await _js.InvokeAsync<IJSObjectReference>(
            "import", "./_content/BlazeUI.Core/blazeui-core.js").ConfigureAwait(false);

    // Prerendering throws InvalidOperationException; Blazor Server circuit
    // teardown throws JSDisconnectedException; cancelled circuits throw
    // TaskCanceledException. None should crash the component.
    internal static bool IsInteropUnavailable(Exception ex)
        => ex is InvalidOperationException or JSDisconnectedException or TaskCanceledException or ObjectDisposedException;

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (IsInteropUnavailable(ex) || ex is JSException)
            {
            }
        }
    }

    // Sync disposal path (e.g. non-async DI scope teardown): the JS module
    // reference cannot be disposed synchronously; the browser side is released
    // with the circuit/page instead.
    public void Dispose()
    {
    }
}
