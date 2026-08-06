namespace BlazeUI.Forms;

/// <summary>
/// Payload for <see cref="BlazeWizard.OnStepChanging"/>: a single awaited,
/// cancellable navigation guard (the MudStepper model). Set <see cref="Cancel"/>
/// to <see langword="true"/> to veto the move.
/// </summary>
public sealed class WizardStepChangingArgs
{
    /// <summary>Creates the arguments for a pending step change.</summary>
    /// <param name="from">The step index being left.</param>
    /// <param name="to">The step index being navigated to.</param>
    public WizardStepChangingArgs(int from, int to)
    {
        From = from;
        To = to;
    }

    /// <summary>The index of the step being left.</summary>
    public int From { get; }

    /// <summary>The index of the step being navigated to.</summary>
    public int To { get; }

    /// <summary>Whether the target step is after the current one.</summary>
    public bool IsForward => To > From;

    /// <summary>Set to <see langword="true"/> to cancel the navigation.</summary>
    public bool Cancel { get; set; }
}
