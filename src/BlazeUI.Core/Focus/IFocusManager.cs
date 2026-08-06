using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Focus;

/// <summary>
/// Manages modal focus containment: trapping Tab inside a container, locking
/// body scroll while any trap is active, and restoring focus to the previously
/// focused element when the trap is released.
/// Safe to call in any render mode - during prerendering (no JS available) every
/// call is a graceful no-op.
/// </summary>
public interface IFocusManager
{
    /// <summary>
    /// Traps focus inside <paramref name="container"/>: focuses its first
    /// focusable descendant, cycles Tab/Shift+Tab within it and locks body
    /// scroll. Returns a handle used to release the trap, or <c>0</c> when
    /// JS interop is unavailable.
    /// </summary>
    ValueTask<long> TrapAsync(ElementReference container);

    /// <summary>
    /// Releases a trap created by <see cref="TrapAsync"/>: unlocks scroll (when
    /// it was the last active trap) and restores focus to the element focused
    /// before the trap was activated.
    /// </summary>
    ValueTask ReleaseAsync(long trapId);
}
