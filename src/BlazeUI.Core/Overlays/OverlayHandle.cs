using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Overlays;

/// <summary>
/// An opaque token for a piece of content registered with the
/// <see cref="IOverlayService"/>. Hold onto it to update or remove the overlay.
/// </summary>
public sealed class OverlayHandle
{
    internal OverlayHandle(RenderFragment content) => Content = content;

    /// <summary>The content rendered by the <c>OverlayHost</c>.</summary>
    internal RenderFragment Content { get; set; }
}
