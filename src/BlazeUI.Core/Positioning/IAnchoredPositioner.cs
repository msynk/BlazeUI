using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Positioning;

/// <summary>
/// Positions a floating element (tooltip, popover, menu) relative to an anchor
/// element and keeps it positioned while the window scrolls or resizes. The
/// floating element must already be rendered with <c>position: fixed</c>; the
/// positioner sets its <c>left</c>/<c>top</c>, reveals it, and stamps the side
/// actually used on it as <c>data-actual-side</c> (the preferred side flips
/// when it would overflow the viewport).
/// Safe to call in any render mode - during prerendering (no JS available)
/// every call is a graceful no-op.
/// </summary>
public interface IAnchoredPositioner
{
    /// <summary>
    /// Positions <paramref name="floating"/> next to <paramref name="anchor"/>
    /// now and re-positions it on every scroll/resize until stopped.
    /// <paramref name="side"/> is <c>"top"</c>/<c>"bottom"</c>/<c>"left"</c>/<c>"right"</c>;
    /// <paramref name="align"/> is <c>"start"</c>/<c>"center"</c>/<c>"end"</c>;
    /// <paramref name="offset"/> is the gap from the anchor in pixels.
    /// Returns a handle used to stop the session, or <c>0</c> when JS interop
    /// is unavailable.
    /// </summary>
    ValueTask<long> StartAsync(ElementReference anchor, ElementReference floating, string side, string align, double offset);

    /// <summary>Stops an auto-positioning session created by <see cref="StartAsync"/>.</summary>
    ValueTask StopAsync(long handle);
}
