namespace BlazeUI.Motion;

/// <summary>
/// The built-in enter animations for <see cref="Motion"/>. All are CSS-driven
/// and honor <c>prefers-reduced-motion</c>.
/// </summary>
public enum MotionAnimation
{
    /// <summary>No animation.</summary>
    None,

    /// <summary>Fade from transparent to opaque.</summary>
    FadeIn,

    /// <summary>Fade in while rising from below.</summary>
    SlideUp,

    /// <summary>Fade in while dropping from above.</summary>
    SlideDown,

    /// <summary>Fade in while entering from the right.</summary>
    SlideLeft,

    /// <summary>Fade in while entering from the left.</summary>
    SlideRight,

    /// <summary>Fade in while scaling up from slightly smaller.</summary>
    ScaleIn,
}
