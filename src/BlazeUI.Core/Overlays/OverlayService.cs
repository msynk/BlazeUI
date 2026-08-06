using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Overlays;

/// <inheritdoc cref="IOverlayService" />
internal sealed class OverlayService : IOverlayService
{
    private readonly List<OverlayHandle> _overlays = [];

    // Snapshot: consumers (e.g. OverlayHost) enumerate while overlays may be
    // added/removed by components rendering in the same batch. Returning the
    // live list caused "Collection was modified" during enumeration.
    public IReadOnlyList<OverlayHandle> Overlays => [.. _overlays];

    public event Action? Changed;

    public OverlayHandle Add(RenderFragment content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var handle = new OverlayHandle(content);
        _overlays.Add(handle);
        Changed?.Invoke();
        return handle;
    }

    public void Update(OverlayHandle handle, RenderFragment content)
    {
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentNullException.ThrowIfNull(content);

        handle.Content = content;
        Changed?.Invoke();
    }

    public void Remove(OverlayHandle handle)
    {
        if (handle is not null && _overlays.Remove(handle))
        {
            Changed?.Invoke();
        }
    }
}
