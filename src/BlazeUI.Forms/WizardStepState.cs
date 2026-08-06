namespace BlazeUI.Forms;

/// <summary>
/// The visual/interaction state of a <see cref="BlazeStep"/> as shown in the
/// <see cref="BlazeWizard"/> step indicator.
/// </summary>
public enum WizardStepState
{
    /// <summary>A step the user has not reached yet.</summary>
    Upcoming,

    /// <summary>The step currently shown.</summary>
    Current,

    /// <summary>A step the user has completed and moved past.</summary>
    Complete,

    /// <summary>A step whose validation failed, blocking forward navigation.</summary>
    Error,

    /// <summary>A step that cannot be activated.</summary>
    Disabled,
}
