namespace BlazeUI.Motion;

/// <summary>
/// Pure CSS class composition for <see cref="Motion"/>, kept separate so the
/// logic is unit-testable without a renderer.
/// </summary>
public static class MotionClasses
{
    /// <summary>Builds the space-separated class list for a motion wrapper.</summary>
    public static string Build(MotionAnimation animation, string? additional = null)
    {
        var css = animation == MotionAnimation.None
            ? "blaze-motion"
            : $"blaze-motion blaze-motion--{Token(animation)}";

        return string.IsNullOrWhiteSpace(additional) ? css : $"{css} {additional.Trim()}";
    }

    /// <summary>The token used in CSS class names for an animation.</summary>
    public static string Token(MotionAnimation animation) => animation switch
    {
        MotionAnimation.None => "none",
        MotionAnimation.FadeIn => "fade-in",
        MotionAnimation.SlideUp => "slide-up",
        MotionAnimation.SlideDown => "slide-down",
        MotionAnimation.SlideLeft => "slide-left",
        MotionAnimation.SlideRight => "slide-right",
        MotionAnimation.ScaleIn => "scale-in",
        _ => throw new ArgumentOutOfRangeException(nameof(animation), animation, null),
    };
}
