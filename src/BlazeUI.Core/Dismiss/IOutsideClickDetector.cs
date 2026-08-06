using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Dismiss;

/// <summary>
/// Receives outside-click notifications from <see cref="IOutsideClickDetector"/>.
/// Implemented by components that light-dismiss (popovers, menus).
/// </summary>
public interface IOutsideClickListener
{
    /// <summary>Called when a pointerdown lands outside every watched element.</summary>
    Task OnOutsidePointerDownAsync();
}

/// <summary>
/// Watches the document for pointerdown events that land outside a set of
/// elements and notifies a listener - the "light dismiss" behavior of
/// non-modal overlays. Safe to call in any render mode - during prerendering
/// (no JS available) every call is a graceful no-op.
/// </summary>
public interface IOutsideClickDetector
{
    /// <summary>
    /// Starts watching: every pointerdown whose target is outside all of
    /// <paramref name="elements"/> invokes
    /// <see cref="IOutsideClickListener.OnOutsidePointerDownAsync"/> on
    /// <paramref name="listener"/>. Returns a handle used to stop watching,
    /// or <c>0</c> when JS interop is unavailable.
    /// </summary>
    ValueTask<long> WatchAsync(IOutsideClickListener listener, params ElementReference[] elements);

    /// <summary>
    /// Stops a watch created by <see cref="WatchAsync"/> and releases the
    /// .NET reference held for its callback.
    /// </summary>
    ValueTask StopAsync(long handle);
}
