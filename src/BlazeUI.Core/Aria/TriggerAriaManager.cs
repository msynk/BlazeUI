using BlazeUI.Core.Focus;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazeUI.Core.Aria;

/// <inheritdoc cref="ITriggerAriaManager" />
internal sealed class TriggerAriaManager : ITriggerAriaManager, IAsyncDisposable, IDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;

    public TriggerAriaManager(IJSRuntime js) => _js = js;

    public async ValueTask SetTriggerDescribedByAsync(ElementReference wrapper, string? describedById)
    {
        try
        {
            var module = await GetModuleAsync().ConfigureAwait(false);
            await module.InvokeVoidAsync("setTriggerDescribedBy", wrapper, describedById).ConfigureAwait(false);
        }
        catch (Exception ex) when (FocusManager.IsInteropUnavailable(ex))
        {
        }
    }

    public async ValueTask SetPopoverTriggerStateAsync(ElementReference wrapper, bool expanded, string? controlsId)
    {
        try
        {
            var module = await GetModuleAsync().ConfigureAwait(false);
            await module.InvokeVoidAsync("setPopoverTriggerState", wrapper, expanded, controlsId).ConfigureAwait(false);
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
