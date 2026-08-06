using BlazeUI.Core.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazeUI.Core.Positioning;

/// <inheritdoc cref="IAnchoredPositioner" />
internal sealed class AnchoredPositioner : IAnchoredPositioner, IAsyncDisposable, IDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;

    public AnchoredPositioner(IJSRuntime js) => _js = js;

    public async ValueTask<long> StartAsync(ElementReference anchor, ElementReference floating, string side, string align, double offset)
    {
        try
        {
            var module = await GetModuleAsync().ConfigureAwait(false);
            return await module.InvokeAsync<long>("autoUpdatePosition", anchor, floating, side, align, offset).ConfigureAwait(false);
        }
        catch (Exception ex) when (FocusManager.IsInteropUnavailable(ex))
        {
            return 0;
        }
    }

    public async ValueTask StopAsync(long handle)
    {
        if (handle == 0 || _module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("stopAutoUpdate", handle).ConfigureAwait(false);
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

    // Sync disposal path (e.g. non-async DI scope teardown): the JS module
    // reference cannot be disposed synchronously; the browser side is released
    // with the circuit/page instead.
    public void Dispose()
    {
    }
}
