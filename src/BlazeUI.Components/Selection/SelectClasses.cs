namespace BlazeUI.Components;

/// <summary>
/// Pure CSS class composition for <see cref="Select{TValue}"/>, kept separate so
/// the logic is unit-testable without a renderer. Reuses the shared size scale.
/// </summary>
public static class SelectClasses
{
    /// <summary>Builds the space-separated class list for a select.</summary>
    public static string Build(Size size, bool invalid, string? additional = null)
    {
        var css = $"blaze-select blaze-select--{InputClasses.SizeToken(size)}";

        if (invalid)
        {
            css += " is-invalid";
        }

        return string.IsNullOrWhiteSpace(additional) ? css : $"{css} {additional.Trim()}";
    }
}
