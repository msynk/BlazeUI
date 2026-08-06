namespace BlazeUI.Components;

/// <summary>
/// A single command shown in a <see cref="CommandPalette"/>. Support type (not a
/// component): a flat, generic-free record so the palette API stays simple.
/// </summary>
/// <param name="Label">The command's display text; also the primary field the filter matches.</param>
/// <param name="Action">Invoked when the command is selected; the palette then closes.</param>
/// <param name="Group">Optional group heading the command is listed under.</param>
/// <param name="Icon">Optional icon name (see <see cref="BlazeUI.Icons.IconNames"/>) shown before the label.</param>
/// <param name="Keywords">Optional extra terms the filter also matches (aliases, synonyms).</param>
public sealed record CommandItem(
    string Label,
    Func<Task> Action,
    string? Group = null,
    string? Icon = null,
    string[]? Keywords = null);
