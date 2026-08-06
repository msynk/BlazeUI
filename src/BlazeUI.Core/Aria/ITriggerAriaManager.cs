using Microsoft.AspNetCore.Components;

namespace BlazeUI.Core.Aria;

/// <summary>
/// Stamps ARIA state onto the real focusable trigger element inside a
/// component-owned wrapper. Components such as <c>Tooltip</c> and
/// <c>Popover</c> wrap arbitrary user content, so they cannot inject
/// attributes into it from Razor - yet screen readers only announce
/// <c>aria-describedby</c>/<c>aria-expanded</c> from the focused element
/// itself. These helpers locate the first focusable element inside the
/// wrapper (falling back to the wrapper) and set the attributes there.
/// Safe to call in any render mode - during prerendering (no JS available)
/// every call is a graceful no-op.
/// </summary>
public interface ITriggerAriaManager
{
    /// <summary>
    /// Sets <c>aria-describedby="<paramref name="describedById"/>"</c> on the
    /// first focusable element inside <paramref name="wrapper"/> (falling back
    /// to the wrapper itself), or removes the attribute when
    /// <paramref name="describedById"/> is <see langword="null"/>.
    /// </summary>
    ValueTask SetTriggerDescribedByAsync(ElementReference wrapper, string? describedById);

    /// <summary>
    /// Stamps popover trigger semantics - <c>aria-haspopup="dialog"</c>,
    /// <c>aria-expanded</c> and <c>aria-controls</c> - on the first focusable
    /// element inside <paramref name="wrapper"/> (falling back to the wrapper
    /// itself). <c>aria-controls</c> is removed when
    /// <paramref name="controlsId"/> is <see langword="null"/>.
    /// </summary>
    ValueTask SetPopoverTriggerStateAsync(ElementReference wrapper, bool expanded, string? controlsId);
}
