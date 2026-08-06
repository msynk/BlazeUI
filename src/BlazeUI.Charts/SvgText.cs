using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazeUI.Charts;

/// <summary>
/// Renders an SVG <c>&lt;text&gt;</c> element. A component is used because Razor
/// reserves the <c>&lt;text&gt;</c> tag in markup; styling is inline (via theme
/// tokens) so it does not depend on a parent component's CSS scope.
/// </summary>
public sealed class SvgText : ComponentBase
{
    /// <summary>The x coordinate.</summary>
    [Parameter] public int X { get; set; }

    /// <summary>The y coordinate.</summary>
    [Parameter] public int Y { get; set; }

    /// <summary>The <c>text-anchor</c> (start | middle | end).</summary>
    [Parameter] public string Anchor { get; set; } = "start";

    /// <summary>The fill color. Defaults to the muted token.</summary>
    [Parameter] public string Fill { get; set; } = "var(--blaze-color-muted)";

    /// <summary>The font size in user units.</summary>
    [Parameter] public int FontSize { get; set; } = 11;

    /// <summary>The <c>font-weight</c>, or <c>null</c> to inherit.</summary>
    [Parameter] public string? Weight { get; set; }

    /// <summary>The <c>dominant-baseline</c>, or <c>null</c> for the default.</summary>
    [Parameter] public string? Baseline { get; set; }

    /// <summary>An optional CSS class.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The text content.</summary>
    [Parameter] public string? Text { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "x", X);
        builder.AddAttribute(2, "y", Y);
        builder.AddAttribute(3, "text-anchor", Anchor);
        builder.AddAttribute(4, "fill", Fill);
        builder.AddAttribute(5, "font-size", FontSize);
        if (Weight is not null)
        {
            builder.AddAttribute(6, "font-weight", Weight);
        }

        if (Baseline is not null)
        {
            builder.AddAttribute(7, "dominant-baseline", Baseline);
        }

        if (Class is not null)
        {
            builder.AddAttribute(8, "class", Class);
        }

        builder.AddContent(9, Text);
        builder.CloseElement();
    }
}
