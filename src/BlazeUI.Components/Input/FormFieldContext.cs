namespace BlazeUI.Components;

/// <summary>
/// Field metadata cascaded by <see cref="FormField"/> to the control it wraps, so
/// <see cref="Input"/>, <see cref="Textarea"/>, <see cref="Select{TValue}"/>,
/// <see cref="Checkbox"/>, <see cref="Switch"/>, <see cref="RadioGroup{TValue}"/>,
/// <see cref="Combobox{TValue}"/>, <see cref="DatePicker"/>, <see cref="Slider"/>
/// and <see cref="RangeSlider"/> can wire up <c>id</c>, <c>aria-describedby</c>,
/// required and invalid state automatically. Explicit parameters on the control
/// always win.
///
/// Labelable controls (Input, Select, Checkbox, Switch, Textarea) associate with
/// the field label through <c>id</c>/<c>for</c>. Controls whose accessible element
/// is a non-labelable <c>&lt;div&gt;</c> (RadioGroup's <c>role=radiogroup</c>,
/// Slider/RangeSlider's <c>role=slider</c> thumbs) cannot use <c>for</c>, so they
/// associate via <c>aria-labelledby</c> pointing at <see cref="LabelId"/> instead.
/// </summary>
public sealed class FormFieldContext
{
    /// <summary>The <c>id</c> the control should use (matches the label's <c>for</c>).</summary>
    public string? ControlId { get; init; }

    /// <summary>
    /// The <c>id</c> of the field's rendered <c>&lt;label&gt;</c>, for controls that
    /// associate via <c>aria-labelledby</c> (non-labelable elements where
    /// <c>&lt;label for&gt;</c> does not bind). Null when the field renders no label.
    /// </summary>
    public string? LabelId { get; init; }

    /// <summary>Space-joined ids of the hint/error elements that are actually rendered.</summary>
    public string? DescribedBy { get; init; }

    /// <summary>Whether the field currently has an error.</summary>
    public bool Invalid { get; init; }

    /// <summary>Whether the field is required.</summary>
    public bool Required { get; init; }
}
