namespace BlazeUI.Components;

/// <summary>
/// Pure CSS class / attribute composition for <see cref="Input"/>, kept separate
/// so the logic is unit-testable without a renderer.
/// </summary>
public static class InputClasses
{
    /// <summary>Builds the space-separated class list for an input.</summary>
    public static string Build(Size size, bool invalid, string? additional = null)
    {
        var css = $"blaze-input blaze-input--{SizeToken(size)}";

        if (invalid)
        {
            css += " is-invalid";
        }

        return string.IsNullOrWhiteSpace(additional) ? css : $"{css} {additional.Trim()}";
    }

    /// <summary>The token used in CSS class names for a size.</summary>
    public static string SizeToken(Size size) => size switch
    {
        Size.Small => "sm",
        Size.Medium => "md",
        Size.Large => "lg",
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };

    /// <summary>The native <c>type</c> attribute value for an <see cref="InputType"/>.</summary>
    public static string HtmlType(InputType type) => type switch
    {
        InputType.Text => "text",
        InputType.Email => "email",
        InputType.Password => "password",
        InputType.Number => "number",
        InputType.Search => "search",
        InputType.Tel => "tel",
        InputType.Url => "url",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
