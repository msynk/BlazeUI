namespace BlazeUI.Components;

/// <summary>
/// Pure CSS class composition for <see cref="Badge"/>, kept separate so it is
/// unit-testable without a renderer.
/// </summary>
public static class BadgeClasses
{
    /// <summary>Builds the space-separated class list for a badge.</summary>
    public static string Build(BadgeVariant variant, string? additional = null)
    {
        var css = $"blaze-badge blaze-badge--{VariantToken(variant)}";
        return string.IsNullOrWhiteSpace(additional) ? css : $"{css} {additional.Trim()}";
    }

    /// <summary>The token used in CSS class names for a badge variant.</summary>
    public static string VariantToken(BadgeVariant variant) => variant switch
    {
        BadgeVariant.Neutral => "neutral",
        BadgeVariant.Accent => "accent",
        BadgeVariant.Success => "success",
        BadgeVariant.Warning => "warning",
        BadgeVariant.Danger => "danger",
        _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null),
    };
}
