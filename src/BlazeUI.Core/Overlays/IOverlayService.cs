using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Overlays;

/// <summary>
/// The BlazeUI "portal": components register content here and the single
/// <c>OverlayHost</c> (placed once at the app root) renders it above everything
/// else, regardless of where the component is declared in the tree. Registered
/// as a scoped service by <c>AddBlazeUICore</c>.
/// </summary>
public interface IOverlayService
{
    /// <summary>The currently registered overlays, in insertion order.</summary>
    IReadOnlyList<OverlayHandle> Overlays { get; }

    /// <summary>Raised whenever the set of overlays (or their content) changes.</summary>
    event Action? Changed;

    /// <summary>Registers content and returns a handle for later updates/removal.</summary>
    OverlayHandle Add(RenderFragment content);

    /// <summary>Replaces the content of an existing overlay.</summary>
    void Update(OverlayHandle handle, RenderFragment content);

    /// <summary>Removes a previously registered overlay.</summary>
    void Remove(OverlayHandle handle);
}
