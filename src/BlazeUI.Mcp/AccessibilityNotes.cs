using BlazeUI.CodeGen;

namespace BlazeUI.Mcp;

/// <summary>
/// Produces accessibility / keyboard guidance for a component. BlazeUI's catalog
/// has no dedicated a11y field, so notes are derived from the component's own
/// description (which frequently states its WAI-ARIA pattern) plus a curated
/// keyboard-interaction note per interactive role, with a generic fallback.
/// </summary>
internal static class AccessibilityNotes
{
    // Curated keyboard notes per component, keyed case-insensitively by name.
    private static readonly Dictionary<string, string> KeyboardByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Button"] = "Activates with Enter and Space; the loading/disabled states block activation and are exposed to assistive tech.",
        ["Dialog"] = "Focus is trapped while open and restored to the trigger on close; Escape closes it; the backdrop is inert to screen readers.",
        ["Drawer"] = "Modal mode traps focus and locks scroll; Escape closes it; focus returns to the trigger on close.",
        ["Tabs"] = "Arrow keys move between tabs (roving tabindex), Home/End jump to the first/last, and the panel is linked via aria-controls.",
        ["Tab"] = "Reached via the parent Tabs' arrow-key navigation; the active tab exposes aria-selected.",
        ["Accordion"] = "Headers are buttons toggled with Enter/Space; expanded state is exposed via aria-expanded.",
        ["AccordionItem"] = "Its header button toggles with Enter/Space and exposes aria-expanded / aria-controls.",
        ["Collapsible"] = "The trigger is a button toggled with Enter/Space and exposes aria-expanded.",
        ["Combobox"] = "Type to filter; Arrow Down/Up move the active option, Enter selects, Escape closes; state is driven by aria-activedescendant.",
        ["Select"] = "Opens with Enter/Space/Arrow keys; typeahead and Arrow keys move the selection; Escape closes.",
        ["DropdownMenu"] = "Enter/Space/Arrow open the menu; Arrow keys move between items, Escape closes and returns focus to the trigger.",
        ["MenuItem"] = "Focused via the menu's Arrow-key navigation; activates with Enter/Space and closes the menu.",
        ["CommandPalette"] = "Opens with Ctrl/Cmd+K; type to search, Arrow keys move the active command (aria-activedescendant), Enter runs it, Escape closes.",
        ["Calendar"] = "A date grid with roving tabindex: Arrow keys move by day, PageUp/PageDown by month, Home/End to week edges; Enter/Space selects.",
        ["DatePicker"] = "Type a date or open the calendar dialog; Escape or an outside click dismisses it; the calendar uses the same grid keyboard model.",
        ["Slider"] = "Arrow keys step the value, PageUp/PageDown take large steps, Home/End jump to min/max; the thumb exposes aria-valuenow/min/max/text.",
        ["RangeSlider"] = "Each thumb is a role=slider focused independently; Arrow/Page/Home/End adjust it and the thumbs cannot cross.",
        ["Switch"] = "role=switch toggled with Enter/Space; the on/off state is exposed via aria-checked.",
        ["Toggle"] = "A two-state button toggled with Enter/Space; the pressed state is exposed via aria-pressed.",
        ["ToggleGroup"] = "Single-select mode behaves as a radiogroup (Arrow keys move selection); multi-select toggles each item with Enter/Space.",
        ["Checkbox"] = "Toggled with Space; supports an indeterminate (mixed) state exposed via aria-checked.",
        ["RadioGroup"] = "Arrow keys move the selection within the group (roving tabindex); only the selected radio is in the tab order.",
        ["Radio"] = "Selected via the parent RadioGroup's Arrow-key navigation.",
        ["Tooltip"] = "Opens on hover (after a delay) or focus and closes on blur/Escape; contains plain text only, never interactive content.",
        ["Popover"] = "Non-modal (no focus trap); Escape or an outside click dismisses it and focus returns to the trigger.",
        ["Pagination"] = "A nav landmark of buttons/links; Tab moves between page controls and the current page exposes aria-current.",
        ["Breadcrumb"] = "A nav landmark; the current page item exposes aria-current=\"page\".",
        ["Sidebar"] = "A nav landmark; items are links with aria-current on the active page and stay labelled when collapsed to icons.",
        ["SidebarItem"] = "A link exposing aria-current=\"page\" when active; its label stays readable when the sidebar is collapsed.",
        ["DataGrid"] = "Sortable headers are buttons (Enter/Space) exposing aria-sort; selection checkboxes toggle with Space; the pager is a labelled landmark.",
        ["Alert"] = "Announced to assistive tech; a dismissible alert's close control is a labelled button.",
        ["Progress"] = "role=progressbar exposing aria-valuenow/min/max; omit the value for the indeterminate state.",
        ["Spinner"] = "Exposes an accessible label by default; set Decorative to hide a purely visual spinner from assistive tech.",
        ["Avatar"] = "Provide Alt so the avatar has an accessible name; the initials fallback is not announced on its own.",
        ["Separator"] = "Decorative by default (role=none); a semantic separator exposes role=separator with its orientation.",
    };

    /// <summary>Builds the a11y notes for <paramref name="component"/>.</summary>
    public static IReadOnlyList<string> For(ComponentMetadata component)
    {
        ArgumentNullException.ThrowIfNull(component);

        var notes = new List<string>();

        // 1) The description itself often states the accessibility contract.
        var description = component.Description;
        if (MentionsAccessibility(description))
        {
            notes.Add(description);
        }

        // 2) A curated keyboard-interaction note when we have one.
        if (KeyboardByName.TryGetValue(component.Name, out var keyboard))
        {
            notes.Add(keyboard);
        }

        // 3) Always finish with the platform-wide guarantee, so every component
        //    returns something actionable (Telerik-parity).
        notes.Add(
            "BlazeUI components are keyboard-accessible and themed through --blaze-* tokens; "
            + "the focus ring uses --blaze-focus-ring and a high-contrast theme ships in the box.");

        return notes;
    }

    private static bool MentionsAccessibility(string text)
    {
        ReadOnlySpan<string> markers = ["accessible", "wai-aria", "aria", "role=", "keyboard", "apg", "screen reader", "assistive"];
        foreach (var marker in markers)
        {
            if (text.Contains(marker, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
