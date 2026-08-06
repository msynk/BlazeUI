namespace BlazeUI.Components;

/// <summary>
/// Pure, allocation-conscious CSS class composition for <see cref="Textarea"/>.
/// Kept separate from the component so the class logic is unit-testable without
/// a renderer.
/// </summary>
public static class TextareaClasses
{
    /// <summary>
    /// Builds the space-separated class list for a textarea.
    /// </summary>
    /// <param name="size">The size.</param>
    /// <param name="invalid">Whether the textarea is in the invalid state.</param>
    /// <param name="additional">Optional caller-supplied classes to append.</param>
    /// <returns>The composed class attribute value.</returns>
    public static string Build(Size size, bool invalid, string? additional = null)
    {
        var builder = new System.Text.StringBuilder("blaze-textarea", capacity: 48);
        builder.Append(" blaze-textarea--").Append(SizeToken(size));

        if (invalid)
        {
            builder.Append(" is-invalid");
        }

        if (!string.IsNullOrWhiteSpace(additional))
        {
            builder.Append(' ').Append(additional.Trim());
        }

        return builder.ToString();
    }

    /// <summary>The token used in CSS class names for a size.</summary>
    public static string SizeToken(Size size) => size switch
    {
        Size.Small => "sm",
        Size.Medium => "md",
        Size.Large => "lg",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };
}
