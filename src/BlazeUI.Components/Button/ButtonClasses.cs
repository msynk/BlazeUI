namespace BlazeUI.Components;

/// <summary>
/// Pure, allocation-conscious CSS class composition for <see cref="Button"/>.
/// Kept separate from the component so the class logic is unit-testable without
/// a renderer.
/// </summary>
public static class ButtonClasses
{
    /// <summary>
    /// Builds the space-separated class list for a button.
    /// </summary>
    /// <param name="variant">The visual variant.</param>
    /// <param name="size">The size.</param>
    /// <param name="loading">Whether the button is in the loading state.</param>
    /// <param name="additional">Optional caller-supplied classes to append.</param>
    /// <returns>The composed class attribute value.</returns>
    public static string Build(ButtonVariant variant, Size size, bool loading, string? additional = null)
    {
        var builder = new System.Text.StringBuilder("blaze-btn", capacity: 48);
        builder.Append(" blaze-btn--").Append(VariantToken(variant));
        builder.Append(" blaze-btn--").Append(SizeToken(size));

        if (loading)
        {
            builder.Append(" is-loading");
        }

        if (!string.IsNullOrWhiteSpace(additional))
        {
            builder.Append(' ').Append(additional.Trim());
        }

        return builder.ToString();
    }

    /// <summary>The token used in CSS class and data attributes for a variant.</summary>
    public static string VariantToken(ButtonVariant variant) => variant switch
    {
        ButtonVariant.Primary => "primary",
        ButtonVariant.Secondary => "secondary",
        ButtonVariant.Outline => "outline",
        ButtonVariant.Ghost => "ghost",
        ButtonVariant.Destructive => "destructive",
        _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null),
    };

    /// <summary>The token used in CSS class names for a size.</summary>
    public static string SizeToken(Size size) => size switch
    {
        Size.Small => "sm",
        Size.Medium => "md",
        Size.Large => "lg",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };

    /// <summary>The native <c>type</c> attribute value for a <see cref="ButtonType"/>.</summary>
    public static string HtmlType(ButtonType type) => type switch
    {
        ButtonType.Button => "button",
        ButtonType.Submit => "submit",
        ButtonType.Reset => "reset",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
