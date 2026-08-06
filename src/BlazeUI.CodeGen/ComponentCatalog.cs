using System.Reflection;
using System.Text.Json;

namespace BlazeUI.CodeGen;

/// <summary>
/// The curated, machine-readable catalog of BlazeUI components. Exposed so tooling
/// and LLM-driven code generation can discover the API reliably and consistently.
/// </summary>
public static class ComponentCatalog
{
    // Used only when the assembly carries no informational version attribute.
    private const string FallbackVersion = "0.1.0";

    /// <summary>
    /// The catalog content version. Follows the assembly's informational version
    /// (stamped from <c>InformationalVersion</c> in Directory.Build.props),
    /// without any "+&lt;git-hash&gt;" metadata suffix.
    /// </summary>
    public static string Version { get; } = GetVersion();

    private static string GetVersion()
    {
        var informational = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informational))
        {
            return FallbackVersion;
        }

        var metadataStart = informational.IndexOf('+', StringComparison.Ordinal);
        return metadataStart >= 0 ? informational[..metadataStart] : informational;
    }

    private static ComponentParameter Param(string name, string type, string? description = null, string? @default = null, bool required = false)
        => new() { Name = name, Type = type, Description = description, Default = @default, Required = required };

    /// <summary>All documented components.</summary>
    public static IReadOnlyList<ComponentMetadata> Components { get; } =
    [
        new()
        {
            Name = "Button",
            Category = "Actions",
            Description = "Accessible button with variants, sizes and a loading state.",
            Example = "<Button Variant=\"ButtonVariant.Primary\" OnClick=\"Save\">Save</Button>",
            Parameters =
            [
                Param("Variant", "ButtonVariant", "Visual emphasis.", "ButtonVariant.Primary"),
                Param("Size", "Size", "Control size.", "Size.Medium"),
                Param("Type", "ButtonType", "Native button type.", "ButtonType.Button"),
                Param("Disabled", "bool", "Disables the button.", "false"),
                Param("Loading", "bool", "Shows a spinner and blocks interaction.", "false"),
                Param("OnClick", "EventCallback<MouseEventArgs>", "Activation handler."),
                Param("ChildContent", "RenderFragment", "Button content."),
            ],
        },
        new()
        {
            Name = "Badge",
            Category = "Data display",
            Description = "Semantic inline status label.",
            Example = "<Badge Variant=\"BadgeVariant.Success\">Active</Badge>",
            Parameters =
            [
                Param("Variant", "BadgeVariant", "Semantic color.", "BadgeVariant.Neutral"),
                Param("ChildContent", "RenderFragment", "Badge content."),
            ],
        },
        new()
        {
            Name = "Card",
            Category = "Layout",
            Description = "Composable surface with optional header and footer slots.",
            Example = "<Card><Header>Title</Header><ChildContent>Body</ChildContent></Card>",
            Parameters =
            [
                Param("Header", "RenderFragment", "Optional header slot."),
                Param("Footer", "RenderFragment", "Optional footer slot."),
                Param("ChildContent", "RenderFragment", "Card body."),
            ],
        },
        new()
        {
            Name = "Input",
            Category = "Forms",
            Description = "Two-way bound text input with sizes, types and an invalid state.",
            Example = "<Input @bind-Value=\"name\" Placeholder=\"Name\" />",
            Parameters =
            [
                Param("Value", "string?", "Bound value (use @bind-Value)."),
                Param("Type", "InputType", "Input kind.", "InputType.Text"),
                Param("Size", "Size", "Control size.", "Size.Medium"),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Placeholder", "string?", "Placeholder text."),
                Param("Disabled", "bool", "Disables the input.", "false"),
                Param("ReadOnly", "bool", "Makes the input read-only.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
            ],
        },
        new()
        {
            Name = "Checkbox",
            Category = "Forms",
            Description = "Accessible checkbox with two-way binding.",
            Example = "<Checkbox @bind-Value=\"agree\">I agree</Checkbox>",
            Parameters =
            [
                Param("Value", "bool", "Checked state (use @bind-Value)."),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Disabled", "bool", "Disables the checkbox.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
                Param("Indeterminate", "bool", "Shows the visually mixed state.", "false"),
                Param("ChildContent", "RenderFragment", "Label content."),
            ],
        },
        new()
        {
            Name = "Select",
            Category = "Forms",
            Description = "Typed dropdown with two-way binding and a placeholder.",
            Example = "<Select Items=\"roles\" @bind-Value=\"role\" Placeholder=\"Choose\" />",
            Parameters =
            [
                Param("Items", "IReadOnlyList<TValue>", "Available options."),
                Param("Value", "TValue?", "Selected value (use @bind-Value)."),
                Param("TextSelector", "Func<TValue, string>?", "Projects an option to its display text."),
                Param("Placeholder", "string?", "Empty-selection placeholder."),
                Param("Size", "Size", "Control size.", "Size.Medium"),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Disabled", "bool", "Disables the select.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
            ],
        },
        new()
        {
            Name = "Combobox",
            Category = "Forms",
            Description = "WAI-ARIA autocomplete: an editable input that filters an anchored listbox; supports custom values and an async items provider.",
            Example = "<Combobox Items=\"cities\" @bind-Value=\"city\" Placeholder=\"Search a city\" />",
            Parameters =
            [
                Param("Items", "IReadOnlyList<TValue>", "Options filtered as the user types; ignored when ItemsProvider is set."),
                Param("Value", "TValue?", "Selected value (use @bind-Value)."),
                Param("TextSelector", "Func<TValue, string>?", "Projects an option to its display text (used for the input text and default filter)."),
                Param("Filter", "Func<TValue, string, bool>?", "Match predicate; defaults to a case-insensitive Contains on the display text."),
                Param("ItemsProvider", "Func<string, ValueTask<IReadOnlyList<TValue>>>?", "Async, debounced source of options; when set Items and Filter are ignored."),
                Param("DebounceMs", "int", "Debounce before an ItemsProvider query runs.", "250"),
                Param("AllowCustomValue", "bool", "Keeps unmatched typed text on Enter/blur instead of reverting.", "false"),
                Param("CustomValueConverter", "Func<string, TValue?>?", "Turns unmatched typed text into a value when AllowCustomValue is on."),
                Param("Placeholder", "string?", "Placeholder shown when empty."),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Disabled", "bool", "Disables the combobox.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("NoResultsText", "string", "Text shown when no option matches.", "\"No results\""),
                Param("LoadingText", "string", "Text shown while an ItemsProvider query is in flight.", "\"Loading…\""),
            ],
        },
        new()
        {
            Name = "Calendar",
            Category = "Forms",
            Description = "WAI-ARIA APG date grid with roving-tabindex keyboard navigation, min/max and disabled dates, and culture-aware month/weekday names.",
            Example = "<Calendar @bind-Value=\"date\" Min=\"@DateOnly.FromDateTime(DateTime.Today)\" />",
            Parameters =
            [
                Param("Value", "DateOnly?", "Selected date (use @bind-Value)."),
                Param("OnSelected", "EventCallback<DateOnly>", "Raised whenever a day is activated (Enter/Space/click), even when it re-selects the current value."),
                Param("Min", "DateOnly?", "Earliest selectable date (inclusive)."),
                Param("Max", "DateOnly?", "Latest selectable date (inclusive)."),
                Param("DisabledDates", "Func<DateOnly, bool>?", "Predicate marking individual dates non-selectable."),
                Param("Culture", "CultureInfo?", "Culture for month/weekday names and first day of week.", "CultureInfo.CurrentCulture"),
                Param("FirstDayOfWeek", "DayOfWeek?", "Overrides the first day of week; defaults to the culture's."),
                Param("ShowAdjacentMonths", "bool", "Shows dimmed, non-selectable days from the adjacent months.", "true"),
                Param("DisplayMonth", "DateOnly?", "The month shown in the grid (use @bind-DisplayMonth for controlled navigation)."),
                Param("PreviousLabel", "string", "Accessible label of the previous-month button.", "\"Previous month\""),
                Param("NextLabel", "string", "Accessible label of the next-month button.", "\"Next month\""),
            ],
        },
        new()
        {
            Name = "DatePicker",
            Category = "Forms",
            Description = "A text input with a popup calendar: typed entry parsed against the culture's short-date pattern plus an accessible role=\"dialog\" calendar, dismissed by Escape or clicking outside.",
            Example = "<DatePicker @bind-Value=\"date\" Placeholder=\"MM/dd/yyyy\" />",
            Parameters =
            [
                Param("Value", "DateOnly?", "Selected date (use @bind-Value)."),
                Param("Min", "DateOnly?", "Earliest selectable date (inclusive)."),
                Param("Max", "DateOnly?", "Latest selectable date (inclusive)."),
                Param("DisabledDates", "Func<DateOnly, bool>?", "Predicate marking individual dates non-selectable in the calendar."),
                Param("Culture", "CultureInfo?", "Culture for parsing, formatting and calendar names.", "CultureInfo.CurrentCulture"),
                Param("FirstDayOfWeek", "DayOfWeek?", "Overrides the calendar's first day of week; defaults to the culture's."),
                Param("Placeholder", "string?", "Placeholder; defaults to the culture's short-date pattern (e.g. MM/dd/yyyy)."),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Disabled", "bool", "Disables the input and toggle.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("Clearable", "bool", "Shows a clear button that resets the value.", "true"),
                Param("CloseOnSelect", "bool", "Closes the popup when a day is selected.", "true"),
                Param("ToggleLabel", "string", "Accessible label of the calendar toggle button.", "\"Choose date\""),
                Param("ClearLabel", "string", "Accessible label of the clear button.", "\"Clear date\""),
                Param("DialogLabel", "string", "Accessible label of the calendar dialog.", "\"Choose date\""),
            ],
        },
        new()
        {
            Name = "Dialog",
            Category = "Overlay",
            Description = "Modal dialog rendered through the overlay portal; Escape/backdrop to close.",
            Example = "<Dialog @bind-Visible=\"open\" Title=\"Confirm\">...</Dialog>",
            Parameters =
            [
                Param("Visible", "bool", "Open state (use @bind-Visible)."),
                Param("Title", "string?", "Heading and accessible label."),
                Param("CloseOnBackdrop", "bool", "Close when the backdrop is clicked.", "true"),
                Param("CloseOnEscape", "bool", "Close when Escape is pressed.", "true"),
                Param("CloseLabel", "string", "Accessible label of the close button.", "\"Close\""),
                Param("ChildContent", "RenderFragment", "Dialog body."),
                Param("Footer", "RenderFragment", "Footer actions."),
            ],
        },
        new()
        {
            Name = "Tabs",
            Category = "Navigation",
            Description = "Accessible tabs (WAI-ARIA) with keyboard navigation; declare <Tab> children.",
            Example = "<Tabs><Tab Title=\"One\">...</Tab></Tabs>",
            Parameters =
            [
                Param("ChildContent", "RenderFragment", "The <Tab> definitions."),
            ],
        },
        new()
        {
            Name = "Accordion",
            Category = "Disclosure",
            Description = "Accessible disclosure sections; declare <AccordionItem> children.",
            Example = "<Accordion><AccordionItem Title=\"Q\">A</AccordionItem></Accordion>",
            Parameters =
            [
                Param("Multiple", "bool", "Allow multiple sections open.", "false"),
                Param("Native", "bool", "Render sections as native <details>/<summary> (zero-JS, works under static SSR); single-open mode uses an HTML exclusive accordion.", "false"),
                Param("ChildContent", "RenderFragment", "The <AccordionItem> sections."),
            ],
        },
        new()
        {
            Name = "Switch",
            Category = "Forms",
            Description = "Accessible toggle switch (role=\"switch\") with two-way binding.",
            Example = "<Switch @bind-Value=\"notifications\">Email notifications</Switch>",
            Parameters =
            [
                Param("Value", "bool", "On/off state (use @bind-Value)."),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Disabled", "bool", "Disables the switch.", "false"),
                Param("Required", "bool", "Renders aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
                Param("ChildContent", "RenderFragment", "Label content."),
            ],
        },
        new()
        {
            Name = "RadioGroup",
            Category = "Forms",
            Description = "Accessible radio group with typed two-way binding; declare <Radio> children.",
            Example = "<RadioGroup TValue=\"string\" Label=\"Plan\" @bind-Value=\"plan\"><Radio Value=\"@(\"pro\")\">Pro</Radio></RadioGroup>",
            Parameters =
            [
                Param("Value", "TValue?", "Selected value (use @bind-Value)."),
                Param("Label", "string?", "Accessible group label (aria-label)."),
                Param("Id", "string?", "The id attribute of the group element."),
                Param("Disabled", "bool", "Disables every radio in the group.", "false"),
                Param("Required", "bool", "Renders aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
                Param("ChildContent", "RenderFragment", "The <Radio> options."),
            ],
        },
        new()
        {
            Name = "Progress",
            Category = "Feedback",
            Description = "Accessible progress bar; indeterminate when Value is null.",
            Example = "<Progress Value=\"60\" Label=\"Uploading\" />",
            Parameters =
            [
                Param("Value", "double?", "Current value; null renders the indeterminate state."),
                Param("Max", "double", "Maximum value.", "100"),
                Param("Label", "string?", "Accessible label (aria-label)."),
                Param("Indeterminate", "bool", "Forces the indeterminate animation.", "false"),
            ],
        },
        new()
        {
            Name = "Skeleton",
            Category = "Feedback",
            Description = "Shimmering loading placeholder, hidden from assistive tech.",
            Example = "<Skeleton Width=\"200px\" Height=\"1rem\" />",
            Parameters =
            [
                Param("Width", "string?", "CSS width (e.g. \"120px\")."),
                Param("Height", "string?", "CSS height (e.g. \"1rem\")."),
                Param("Rounded", "bool", "Renders a circle instead of a bar.", "false"),
            ],
        },
        new()
        {
            Name = "Avatar",
            Category = "Data display",
            Description = "User avatar: image when Src is set, initials circle otherwise.",
            Example = "<Avatar Initials=\"SY\" Alt=\"Saleh\" Size=\"Size.Large\" />",
            Parameters =
            [
                Param("Src", "string?", "Image URL."),
                Param("Alt", "string?", "Accessible name (alt or aria-label)."),
                Param("Initials", "string?", "Initials shown without an image."),
                Param("Size", "Size", "Avatar size.", "Size.Medium"),
            ],
        },
        new()
        {
            Name = "Kbd",
            Category = "Data display",
            Description = "Semantic keyboard key hint styled as a keycap.",
            Example = "<Kbd>Ctrl</Kbd> + <Kbd>K</Kbd>",
            Parameters =
            [
                Param("ChildContent", "RenderFragment", "The key text."),
            ],
        },
        new()
        {
            Name = "Separator",
            Category = "Layout",
            Description = "Horizontal or vertical divider, decorative or semantic.",
            Example = "<Separator />",
            Parameters =
            [
                Param("Orientation", "Orientation", "The axis.", "Orientation.Horizontal"),
                Param("Decorative", "bool", "role=\"none\" when true; semantic separator otherwise.", "true"),
            ],
        },
        new()
        {
            Name = "Breadcrumb",
            Category = "Navigation",
            Description = "Accessible breadcrumb trail; declare <BreadcrumbItem> children.",
            Example = "<Breadcrumb><BreadcrumbItem Href=\"/\">Home</BreadcrumbItem><BreadcrumbItem>Settings</BreadcrumbItem></Breadcrumb>",
            Parameters =
            [
                Param("Label", "string", "Accessible landmark label.", "\"Breadcrumb\""),
                Param("ChildContent", "RenderFragment", "The <BreadcrumbItem> entries."),
            ],
        },
        new()
        {
            Name = "Textarea",
            Category = "Forms",
            Description = "Two-way bound multi-line text input with sizes and an invalid state.",
            Example = "<Textarea @bind-Value=\"bio\" Rows=\"4\" Placeholder=\"Tell us about you\" />",
            Parameters =
            [
                Param("Value", "string?", "Bound value (use @bind-Value)."),
                Param("Rows", "int", "Visible text rows.", "3"),
                Param("Size", "Size", "Control size.", "Size.Medium"),
                Param("Id", "string?", "The id attribute (e.g. to pair with FormField's For)."),
                Param("Placeholder", "string?", "Placeholder text."),
                Param("Disabled", "bool", "Disables the textarea.", "false"),
                Param("ReadOnly", "bool", "Makes the textarea read-only.", "false"),
                Param("Required", "bool", "Renders required/aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
            ],
        },
        new()
        {
            Name = "Tooltip",
            Category = "Overlay",
            Description = "APG tooltip: opens on hover (with delay) or focus, anchored to its trigger. Plain text only - never interactive content.",
            Example = "<Tooltip Text=\"Save your changes\"><Button>Save</Button></Tooltip>",
            Parameters =
            [
                Param("Text", "string", "The tooltip text (plain, non-interactive).", required: true),
                Param("Side", "FloatingSide", "Preferred side of the trigger.", "FloatingSide.Top"),
                Param("OpenDelayMs", "int", "Hover open delay in milliseconds; focus opens instantly.", "500"),
                Param("ChildContent", "RenderFragment", "The trigger content."),
            ],
        },
        new()
        {
            Name = "Popover",
            Category = "Overlay",
            Description = "Non-modal anchored popover (role=\"dialog\", no focus trap) dismissed by Escape or clicking outside.",
            Example = "<Popover @bind-Open=\"open\"><TriggerContent><Button>Details</Button></TriggerContent><ChildContent>...</ChildContent></Popover>",
            Parameters =
            [
                Param("Open", "bool", "Open state (use @bind-Open)."),
                Param("Side", "FloatingSide", "Preferred side of the trigger.", "FloatingSide.Bottom"),
                Param("Align", "FloatingAlign", "Alignment along the trigger edge.", "FloatingAlign.Center"),
                Param("TriggerContent", "RenderFragment", "The trigger (should contain a button)."),
                Param("ChildContent", "RenderFragment", "The panel content."),
            ],
        },
        new()
        {
            Name = "DropdownMenu",
            Category = "Menus",
            Description = "APG menu button: anchored command menu with full keyboard navigation; declare <MenuItem> children.",
            Example = "<DropdownMenu TriggerText=\"Options\"><MenuItem OnClick=\"Rename\">Rename</MenuItem><MenuSeparator /><MenuItem Destructive=\"true\" OnClick=\"Delete\">Delete</MenuItem></DropdownMenu>",
            Parameters =
            [
                Param("Open", "bool", "Open state (use @bind-Open)."),
                Param("TriggerText", "string?", "Trigger button label."),
                Param("TriggerContent", "RenderFragment", "Custom trigger content (wins over TriggerText)."),
                Param("Side", "FloatingSide", "Preferred side of the trigger.", "FloatingSide.Bottom"),
                Param("Align", "FloatingAlign", "Alignment along the trigger edge.", "FloatingAlign.Start"),
                Param("ChildContent", "RenderFragment", "The <MenuItem>/<MenuSeparator> children."),
            ],
        },
        new()
        {
            Name = "BarChart",
            Category = "Charts",
            Description = "Native SVG bar chart (no JavaScript) with single- or multi-series data (grouped or stacked), a legend, axis titles and an accessible data table.",
            Example = "<BarChart Series=\"series\" Labels=\"months\" Stacked=\"true\" Title=\"Revenue\" />",
            Parameters =
            [
                Param("Values", "IReadOnlyList<double>", "Bar values for a single unnamed series (mutually exclusive with Series)."),
                Param("Series", "IReadOnlyList<ChartSeries>?", "Named series for grouped/stacked bars (mutually exclusive with Values)."),
                Param("Labels", "IReadOnlyList<string>?", "X-axis category labels."),
                Param("Stacked", "bool", "Stacks series per category instead of grouping them side-by-side.", "false"),
                Param("ShowLegend", "bool?", "Shows the legend; defaults to on when there is more than one series."),
                Param("AccessibleTable", "bool", "Renders a visually-hidden data table as the text alternative.", "true"),
                Param("XAxisTitle", "string?", "X axis title."),
                Param("YAxisTitle", "string?", "Y axis title."),
                Param("Title", "string?", "Accessible title."),
                Param("Width", "int", "SVG view width.", "640"),
                Param("Height", "int", "SVG view height.", "240"),
            ],
        },
        new()
        {
            Name = "LineChart",
            Category = "Charts",
            Description = "Native SVG line chart (no JavaScript) with single- or multi-series polylines, an optional legend, axis titles, dash-pattern differentiation and an accessible data table.",
            Example = "<LineChart Series=\"series\" Labels=\"months\" UsePatterns=\"true\" Title=\"Active users\" />",
            Parameters =
            [
                Param("Values", "IReadOnlyList<double>", "Values for a single unnamed series (mutually exclusive with Series)."),
                Param("Series", "IReadOnlyList<ChartSeries>?", "Named series, each drawn as its own polyline (mutually exclusive with Values)."),
                Param("Labels", "IReadOnlyList<string>?", "X-axis category labels."),
                Param("ShowLegend", "bool?", "Shows the legend; defaults to on when there is more than one series."),
                Param("UsePatterns", "bool", "Varies the stroke-dash pattern per series so lines differ without color.", "false"),
                Param("AccessibleTable", "bool", "Renders a visually-hidden data table as the text alternative.", "true"),
                Param("XAxisTitle", "string?", "X axis title."),
                Param("YAxisTitle", "string?", "Y axis title."),
                Param("Title", "string?", "Accessible title/summary."),
                Param("Width", "int", "SVG view width.", "640"),
                Param("Height", "int", "SVG view height.", "240"),
            ],
        },
        new()
        {
            Name = "PieChart",
            Category = "Charts",
            Description = "Native SVG pie / donut chart (no JavaScript) with per-slice tooltips, an optional legend, percentage labels and an accessible data table.",
            Example = "<PieChart Values=\"data\" Labels=\"regions\" Donut=\"true\" ShowPercentages=\"true\" Title=\"Traffic by region\" />",
            Parameters =
            [
                Param("Values", "IReadOnlyList<double>", "Slice values for a single dataset (mutually exclusive with Series)."),
                Param("Series", "IReadOnlyList<ChartSeries>?", "Named series; each contributes one slice sized by the sum of its values (mutually exclusive with Values)."),
                Param("Labels", "IReadOnlyList<string>?", "Slice labels for the Values path."),
                Param("Donut", "bool", "Renders a donut (a hole in the middle) instead of a full pie.", "false"),
                Param("InnerRadius", "double", "Donut hole radius as a fraction (0..1) of the outer radius.", "0.6"),
                Param("ShowPercentages", "bool", "Draws the percentage inside each slice.", "false"),
                Param("ShowLegend", "bool?", "Shows the legend.", "true"),
                Param("AccessibleTable", "bool", "Renders a visually-hidden data table as the text alternative.", "true"),
                Param("Title", "string?", "Accessible title/summary."),
                Param("Width", "int", "SVG view width.", "260"),
                Param("Height", "int", "SVG view height.", "260"),
            ],
        },
        new()
        {
            Name = "DataGrid",
            Category = "Data display",
            Description = "Strongly-typed data grid with click-to-sort headers, an optional quick filter, paging or virtualization, row selection and an async items provider; declare <DataGridColumn> children.",
            Example = "<DataGrid Items=\"people\" Filterable=\"true\" PageSize=\"10\"><DataGridColumn Title=\"Name\" Value=\"@(p => p.Name)\" /></DataGrid>",
            Parameters =
            [
                Param("Items", "IReadOnlyList<TItem>?", "The in-memory rows; exactly one of Items/ItemsProvider must be set."),
                Param("ItemsProvider", "DataGridItemsProvider<TItem>?", "Async row loader (server-style paging/sorting/filtering); exactly one of Items/ItemsProvider must be set."),
                Param("ChildContent", "RenderFragment", "The <DataGridColumn> definitions."),
                Param("Filterable", "bool", "Shows a quick-filter search box.", "false"),
                Param("FilterDebounceMs", "int", "Debounce (ms) before the quick filter reloads an ItemsProvider; in-memory filtering stays immediate.", "300"),
                Param("PageSize", "int?", "Rows per page; unset renders all rows. Ignored while Virtualize is on."),
                Param("SelectionMode", "DataGridSelectionMode", "Row selection: None, Single (row click) or Multiple (checkbox column).", "DataGridSelectionMode.None"),
                Param("SelectedItems", "IReadOnlyCollection<TItem>?", "Selected rows (use @bind-SelectedItems)."),
                Param("SelectedItem", "TItem?", "Selected row in Single mode (use @bind-SelectedItem)."),
                Param("SelectionComparer", "IEqualityComparer<TItem>?", "Equality comparer for the selection set; supply one so selection survives an ItemsProvider reload of non-record rows."),
                Param("Virtualize", "bool", "Renders rows through Blazor's <Virtualize> in a scroll viewport instead of paging.", "false"),
                Param("ItemSize", "float", "Expected row height in pixels used by virtualization.", "40"),
                Param("MaxHeight", "string?", "CSS max-height of the scroll viewport; defaults to 24rem while virtualizing."),
                Param("ResizableColumns", "bool", "Enables user column resizing for every column (per-column Resizable also opts one in).", "false"),
                Param("ReorderableColumns", "bool", "Enables user column reordering for every column (Ctrl+Arrow on a focused header).", "false"),
                Param("FilterableColumns", "bool", "Enables the Excel-like value filter menu for every column (in-memory Items grids only).", "false"),
                Param("OnColumnReordered", "EventCallback<DataGridColumnReordered>", "Raised after a column is moved, with its old and new display index."),
                Param("OnStateChanged", "EventCallback<DataGridState>", "Raised when the persisted view changes (sort, filter, paging, or a column's order/width/pin/visibility)."),
                Param("EmptyText", "string", "Text shown when there are no rows.", "\"No data\""),
                Param("LoadingText", "string", "Text announced/shown while an ItemsProvider request is in flight.", "\"Loading…\""),
                Param("ErrorText", "string", "Text shown when an ItemsProvider request fails.", "\"Failed to load data.\""),
                Param("RetryText", "string", "Label of the retry button in the error state.", "\"Retry\""),
                Param("SelectRowLabel", "string", "Accessible label of each row checkbox in Multiple mode.", "\"Select row\""),
                Param("SelectAllLabel", "string", "Accessible label of the header select-all checkbox.", "\"Select all rows on this page\""),
                Param("SearchPlaceholder", "string", "Placeholder of the quick-filter box.", "\"Search…\""),
                Param("SearchLabel", "string", "Accessible label of the quick-filter box.", "\"Search\""),
                Param("PrevText", "string", "Label of the previous-page button.", "\"Prev\""),
                Param("NextText", "string", "Label of the next-page button.", "\"Next\""),
                Param("PaginationLabel", "string", "Accessible label of the pager landmark.", "\"Pagination\""),
                Param("PageStatusFormat", "string", "Pager status format; {0} page, {1} page count.", "\"Page {0} of {1}\""),
                Param("ItemCountSingularFormat", "string", "Row-count format for exactly one row; {0} count.", "\"{0} item\""),
                Param("ItemCountPluralFormat", "string", "Row-count format for zero or several rows; {0} count.", "\"{0} items\""),
                Param("ResizeColumnLabelFormat", "string", "Accessible label format of a resize handle; {0} is the column title.", "\"Resize {0}\""),
                Param("FilterColumnLabelFormat", "string", "Accessible label format of a filter trigger; {0} is the column title.", "\"Filter {0}\""),
                Param("FilterSelectAllLabel", "string", "Label of the select-all checkbox in a column filter menu.", "\"(Select all)\""),
                Param("FilterSearchPlaceholder", "string", "Placeholder of the search box in a column filter menu.", "\"Search values…\""),
                Param("FilterApplyText", "string", "Label of the apply button in a column filter menu.", "\"Apply\""),
                Param("FilterClearText", "string", "Label of the clear button in a column filter menu.", "\"Clear\""),
                Param("FilterBlanksText", "string", "Text shown for blank cell values in a column filter menu.", "\"(Blanks)\""),
                Param("MaxFilterValues", "int", "Maximum distinct values rendered in a column filter menu; the search narrows the full cached list.", "500"),
                Param("FilterTruncatedFormat", "string", "Truncation note format in a column filter menu; {0} is the number of values shown.", "\"Showing first {0} values\""),
            ],
        },
        new()
        {
            Name = "DataGridColumn",
            Category = "Data display",
            Description = "A column definition; must be used inside a DataGrid. TItem/TValue are inferred from the Value selector.",
            Example = "<DataGridColumn Title=\"Name\" Value=\"@(p => p.Name)\" />",
            Parameters =
            [
                Param("Title", "string?", "The column header text."),
                Param("Key", "string?", "Stable sort key sent to an ItemsProvider; defaults to Title."),
                Param("Value", "Func<TItem, TValue>", "Selects the cell value; drives display and sorting.", required: true),
                Param("Format", "string?", "Format string applied to IFormattable values."),
                Param("Sortable", "bool", "Whether the column is sortable.", "true"),
                Param("Resizable", "bool", "Whether the user can resize this column (grid ResizableColumns enables all).", "false"),
                Param("Reorderable", "bool", "Whether the user can reorder this column (grid ReorderableColumns enables all).", "false"),
                Param("Filterable", "bool", "Whether this column shows an Excel-like value filter menu (in-memory grids only).", "false"),
                Param("Pinned", "DataGridPinPosition", "Where the column is initially frozen: None, Left or Right.", "DataGridPinPosition.None"),
                Param("MinWidth", "double?", "Minimum pixel width the column may be resized to; defaults to the grid minimum (48)."),
                Param("Width", "double?", "Initial explicit pixel width, or null for auto width."),
                Param("ChildContent", "RenderFragment<TItem>", "Custom cell template replacing the value text."),
            ],
        },
        new()
        {
            Name = "Alert",
            Category = "Feedback",
            Description = "Inline callout with semantic variants, icon and optional dismiss.",
            Example = "<Alert Variant=\"AlertVariant.Success\" Title=\"Saved\">Your changes are safe.</Alert>",
            Parameters =
            [
                Param("Variant", "AlertVariant", "Semantic style.", "AlertVariant.Info"),
                Param("Title", "string?", "Optional bold title above the body."),
                Param("Dismissible", "bool", "Shows a close button.", "false"),
                Param("Visible", "bool", "Visibility (use @bind-Visible).", "true"),
                Param("OnDismiss", "EventCallback", "Raised when the close button dismisses the alert."),
                Param("ChildContent", "RenderFragment", "Alert body."),
            ],
        },
        new()
        {
            Name = "Spinner",
            Category = "Feedback",
            Description = "Accessible, CSS-only loading indicator.",
            Example = "<Spinner Label=\"Loading users\" />",
            Parameters =
            [
                Param("Size", "Size", "Spinner size.", "Size.Medium"),
                Param("Label", "string", "Accessible label.", "\"Loading\""),
                Param("Decorative", "bool", "Hides the spinner from assistive tech.", "false"),
            ],
        },
        new()
        {
            Name = "ToastHost",
            Category = "Feedback",
            Description = "Renders toasts from IToastService; place once at the app root.",
            Example = "<ToastHost MaxVisible=\"3\" />",
            Parameters =
            [
                Param("MaxVisible", "int", "Maximum toasts shown at once; extras queue.", "5"),
            ],
        },
        new()
        {
            Name = "FormField",
            Category = "Forms",
            Description = "Accessible field wrapper: label, hint and error message around a control.",
            Example = "<FormField Label=\"Email\" For=\"email\"><Input Id=\"email\" /></FormField>",
            Parameters =
            [
                Param("Label", "string?", "The field label text."),
                Param("For", "string?", "The id of the labelled control."),
                Param("Hint", "string?", "Helper text shown when there is no error."),
                Param("Error", "string?", "Error message; replaces the hint."),
                Param("Required", "bool", "Renders a required asterisk.", "false"),
                Param("ChildContent", "RenderFragment", "The wrapped control."),
            ],
        },
        new()
        {
            Name = "Radio",
            Category = "Forms",
            Description = "A single radio option; must be used inside a RadioGroup.",
            Example = "<Radio Value=\"@(\"pro\")\">Pro</Radio>",
            Parameters =
            [
                Param("Value", "TValue?", "The value this radio represents."),
                Param("Disabled", "bool", "Disables this radio.", "false"),
                Param("ChildContent", "RenderFragment", "Label content."),
            ],
        },
        new()
        {
            Name = "Tab",
            Category = "Navigation",
            Description = "A single tab definition; must be used inside Tabs.",
            Example = "<Tab Title=\"One\">Panel content</Tab>",
            Parameters =
            [
                Param("Title", "string?", "The tab label shown in the tab strip."),
                Param("Disabled", "bool", "Disables the tab.", "false"),
                Param("ChildContent", "RenderFragment", "The panel content."),
            ],
        },
        new()
        {
            Name = "AccordionItem",
            Category = "Disclosure",
            Description = "A single accordion section; must be used inside an Accordion.",
            Example = "<AccordionItem Title=\"Question\">Answer</AccordionItem>",
            Parameters =
            [
                Param("Title", "string?", "The header text."),
                Param("Disabled", "bool", "Disables the section.", "false"),
                Param("InitiallyOpen", "bool", "Starts expanded.", "false"),
                Param("ChildContent", "RenderFragment", "The section body."),
            ],
        },
        new()
        {
            Name = "BreadcrumbItem",
            Category = "Navigation",
            Description = "One breadcrumb entry; a link with Href, plain text otherwise.",
            Example = "<BreadcrumbItem Href=\"/\">Home</BreadcrumbItem>",
            Parameters =
            [
                Param("Href", "string?", "The link target."),
                Param("Current", "bool", "Marks the current page (aria-current).", "false"),
                Param("ChildContent", "RenderFragment", "The item content."),
            ],
        },
        new()
        {
            Name = "MenuItem",
            Category = "Menus",
            Description = "One command in a DropdownMenu (role=\"menuitem\").",
            Example = "<MenuItem OnClick=\"Rename\">Rename</MenuItem>",
            Parameters =
            [
                Param("OnClick", "EventCallback", "Activation handler; the menu closes afterwards."),
                Param("Disabled", "bool", "Makes the item inert but still focusable.", "false"),
                Param("Destructive", "bool", "Applies danger styling.", "false"),
                Param("ChildContent", "RenderFragment", "The item content."),
            ],
        },
        new()
        {
            Name = "MenuSeparator",
            Category = "Menus",
            Description = "Decorative divider between groups of menu items.",
            Example = "<MenuSeparator />",
            Parameters =
            [
                Param("Class", "string?", "Extra CSS classes."),
            ],
        },
        new()
        {
            Name = "Slider",
            Category = "Forms",
            Description = "Accessible single-thumb slider (role=\"slider\") with keyboard, click and drag; two-way bound.",
            Example = "<Slider @bind-Value=\"volume\" Min=\"0\" Max=\"100\" Step=\"5\" AriaLabel=\"Volume\" />",
            Parameters =
            [
                Param("Value", "double", "Current value (use @bind-Value)."),
                Param("Min", "double", "Minimum value.", "0"),
                Param("Max", "double", "Maximum value.", "100"),
                Param("Step", "double", "Step the value snaps to.", "1"),
                Param("LargeStep", "double", "PageUp/PageDown increment; 0 means ten steps.", "0"),
                Param("Disabled", "bool", "Disables the slider.", "false"),
                Param("Orientation", "Orientation", "The axis.", "Orientation.Horizontal"),
                Param("ValueFormat", "Func<double, string>?", "Formats the value for aria-valuetext/tooltip."),
                Param("AriaLabel", "string?", "Accessible label for the thumb."),
                Param("Id", "string?", "The id of the thumb (defaults to FormField's control id)."),
                Param("Required", "bool", "Renders aria-required.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
            ],
        },
        new()
        {
            Name = "RangeSlider",
            Category = "Forms",
            Description = "Accessible two-thumb range slider (role=\"slider\" per thumb); the thumbs cannot cross.",
            Example = "<RangeSlider @bind-LowValue=\"min\" @bind-HighValue=\"max\" Min=\"0\" Max=\"1000\" Step=\"50\" AriaLabel=\"Price\" />",
            Parameters =
            [
                Param("LowValue", "double", "Lower bound (use @bind-LowValue)."),
                Param("HighValue", "double", "Upper bound (use @bind-HighValue).", "100"),
                Param("Min", "double", "Minimum value.", "0"),
                Param("Max", "double", "Maximum value.", "100"),
                Param("Step", "double", "Step each thumb snaps to.", "1"),
                Param("LargeStep", "double", "PageUp/PageDown increment; 0 means ten steps.", "0"),
                Param("Disabled", "bool", "Disables the slider.", "false"),
                Param("Orientation", "Orientation", "The axis.", "Orientation.Horizontal"),
                Param("ValueFormat", "Func<double, string>?", "Formats each value for aria-valuetext/tooltip."),
                Param("AriaLabel", "string?", "Accessible base label; thumbs announce \"{label} minimum/maximum\"."),
                Param("Id", "string?", "The id of the lower thumb (defaults to FormField's control id)."),
                Param("Required", "bool", "Renders aria-required on the lower thumb.", "false"),
                Param("Invalid", "bool", "Applies the error state.", "false"),
            ],
        },
        new()
        {
            Name = "Toggle",
            Category = "Forms",
            Description = "A single two-state toggle button (aria-pressed), distinct from Switch; two-way bound.",
            Example = "<Toggle @bind-Pressed=\"bold\" aria-label=\"Bold\"><Icon Name=\"@IconNames.Bold\" /></Toggle>",
            Parameters =
            [
                Param("Pressed", "bool", "Pressed state (use @bind-Pressed)."),
                Param("Disabled", "bool", "Disables the toggle.", "false"),
                Param("ChildContent", "RenderFragment", "Button content (text or icon)."),
            ],
        },
        new()
        {
            Name = "ToggleGroup",
            Category = "Forms",
            Description = "Segmented control / toggle group; a radiogroup single-select (@bind-Value) or a multi-select group (@bind-Values). Declare <ToggleGroupItem> children.",
            Example = "<ToggleGroup TValue=\"string\" @bind-Value=\"view\" Label=\"View\"><ToggleGroupItem Value=\"@(\"list\")\">List</ToggleGroupItem><ToggleGroupItem Value=\"@(\"grid\")\">Grid</ToggleGroupItem></ToggleGroup>",
            Parameters =
            [
                Param("Value", "TValue?", "Selected value in single-select mode (use @bind-Value)."),
                Param("Values", "IReadOnlyCollection<TValue>?", "Selected values in multi-select mode (use @bind-Values)."),
                Param("Multiple", "bool", "Allows several items pressed at once (role=\"group\").", "false"),
                Param("Disabled", "bool", "Disables every item.", "false"),
                Param("Orientation", "Orientation", "The axis.", "Orientation.Horizontal"),
                Param("Label", "string?", "Accessible group label (aria-label)."),
                Param("ChildContent", "RenderFragment", "The <ToggleGroupItem> children."),
            ],
        },
        new()
        {
            Name = "ToggleGroupItem",
            Category = "Forms",
            Description = "One item in a ToggleGroup (a radio or an aria-pressed button); must be used inside a ToggleGroup.",
            Example = "<ToggleGroupItem Value=\"@(\"grid\")\">Grid</ToggleGroupItem>",
            Parameters =
            [
                Param("Value", "TValue?", "The value this item represents."),
                Param("Disabled", "bool", "Disables this item.", "false"),
                Param("ChildContent", "RenderFragment", "Item content (text or icon)."),
            ],
        },
        new()
        {
            Name = "Collapsible",
            Category = "Disclosure",
            Description = "A single accessible disclosure: a trigger button over an animated region; two-way bound with @bind-Open.",
            Example = "<Collapsible Title=\"Details\" @bind-Open=\"open\">Hidden content</Collapsible>",
            Parameters =
            [
                Param("Open", "bool", "Whether the region is expanded (use @bind-Open)."),
                Param("Disabled", "bool", "Disables the trigger.", "false"),
                Param("Native", "bool", "Render as a native <details>/<summary> disclosure (zero-JS, works under static SSR); the open state is then uncontrolled.", "false"),
                Param("Title", "string?", "Trigger label used when TriggerContent is not set."),
                Param("TriggerContent", "RenderFragment", "Custom trigger content (wins over Title)."),
                Param("ChildContent", "RenderFragment", "The collapsible body."),
            ],
        },
        new()
        {
            Name = "Pagination",
            Category = "Navigation",
            Description = "Standalone accessible pager: a nav landmark of page buttons with ellipsis and first/prev/next/last; two-way bound with @bind-Page.",
            Example = "<Pagination @bind-Page=\"page\" TotalItems=\"240\" PageSize=\"10\" />",
            Parameters =
            [
                Param("Page", "int", "Current 1-based page (use @bind-Page).", "1"),
                Param("TotalPages", "int", "Total pages; ignored when TotalItems is set.", "1"),
                Param("TotalItems", "int?", "Total items; the page count is ceil(TotalItems / PageSize)."),
                Param("PageSize", "int", "Items per page, used with TotalItems.", "10"),
                Param("SiblingCount", "int", "Page numbers shown on each side of the current page.", "1"),
                Param("ShowFirstLast", "bool", "Shows the jump-to-first/last buttons.", "true"),
                Param("HrefBuilder", "Func<int, string>?", "When set, renders page controls as real <a href> links (zero-JS, works under static SSR) instead of buttons; PageChanged is not raised in this mode."),
                Param("Label", "string", "Accessible label of the nav landmark.", "\"Pagination\""),
                Param("PrevLabel", "string", "Accessible label of the previous-page button.", "\"Previous page\""),
                Param("NextLabel", "string", "Accessible label of the next-page button.", "\"Next page\""),
                Param("FirstLabel", "string", "Accessible label of the first-page button.", "\"First page\""),
                Param("LastLabel", "string", "Accessible label of the last-page button.", "\"Last page\""),
                Param("PageLabelFormat", "string", "Accessible label format per page; {0} is the page number.", "\"Page {0}\""),
                Param("Disabled", "bool", "Disables the whole pager.", "false"),
            ],
        },
        new()
        {
            Name = "Drawer",
            Category = "Overlay",
            Description = "Edge-anchored modal panel (Sheet) rendered through the overlay portal; slides in from a logical side, with an optional non-modal slide-over mode. Escape/backdrop to close.",
            Example = "<Drawer @bind-Open=\"open\" Side=\"DrawerSide.End\" Title=\"Filters\">...</Drawer>",
            Parameters =
            [
                Param("Open", "bool", "Open state (use @bind-Open)."),
                Param("Side", "DrawerSide", "The edge the drawer is anchored to (Start/End are RTL-aware).", "DrawerSide.End"),
                Param("Size", "Size", "Panel width (Start/End) or height (Top/Bottom).", "Size.Medium"),
                Param("Title", "string?", "Heading and accessible label."),
                Param("Modal", "bool", "Renders a backdrop, traps focus and locks scroll; false is a non-modal slide-over.", "true"),
                Param("CloseOnBackdrop", "bool", "Close when the backdrop is clicked (modal only).", "true"),
                Param("CloseOnEscape", "bool", "Close when Escape is pressed.", "true"),
                Param("CloseLabel", "string", "Accessible label of the close button.", "\"Close\""),
                Param("ChildContent", "RenderFragment", "Drawer body."),
                Param("Footer", "RenderFragment", "Footer actions."),
            ],
        },
        new()
        {
            Name = "Sidebar",
            Category = "Navigation",
            Description = "Collapsible application navigation landmark (a <nav>) with a mini icon-rail mode; declare <SidebarItem> and <SidebarGroup> children. For a mobile off-canvas pattern, place it inside a Drawer.",
            Example = "<Sidebar @bind-Collapsed=\"collapsed\" Label=\"Main\"><SidebarItem Href=\"/\" Icon=\"@IconNames.Home\" Label=\"Home\" Active=\"true\" /></Sidebar>",
            Parameters =
            [
                Param("Collapsed", "bool", "Whether the sidebar is collapsed to its icon rail (use @bind-Collapsed)."),
                Param("Collapsible", "bool", "Shows the built-in collapse toggle button.", "true"),
                Param("Side", "SidebarSide", "Which edge the sidebar sits on (RTL-aware).", "SidebarSide.Start"),
                Param("Label", "string", "Accessible label for the nav landmark.", "\"Main\""),
                Param("ToggleLabel", "string", "Accessible label of the collapse toggle button.", "\"Toggle sidebar\""),
                Param("ChildContent", "RenderFragment", "The <SidebarItem> and <SidebarGroup> children."),
            ],
        },
        new()
        {
            Name = "SidebarItem",
            Category = "Navigation",
            Description = "A navigation entry inside a Sidebar: an <a href> (aria-current when Active) or an inert span when Disabled. The label stays accessible when the sidebar is collapsed.",
            Example = "<SidebarItem Href=\"/settings\" Icon=\"@IconNames.Settings\" Label=\"Settings\" />",
            Parameters =
            [
                Param("Href", "string?", "The link target."),
                Param("Icon", "string?", "Icon name (IconNames) shown before the label."),
                Param("Label", "string?", "The link label; kept visually-hidden (still read) when collapsed."),
                Param("Active", "bool", "Marks the current page (aria-current=\"page\").", "false"),
                Param("Disabled", "bool", "Renders an inert, non-focusable item.", "false"),
                Param("ChildContent", "RenderFragment", "Custom item content, replacing the label text."),
            ],
        },
        new()
        {
            Name = "SidebarGroup",
            Category = "Navigation",
            Description = "A collapsible section within a Sidebar (the Collapsible disclosure pattern); its items always show when the sidebar is collapsed to icons.",
            Example = "<SidebarGroup Label=\"Workspace\" @bind-Open=\"open\"><SidebarItem Href=\"/team\" Label=\"Team\" /></SidebarGroup>",
            Parameters =
            [
                Param("Open", "bool", "Whether the section is expanded (use @bind-Open).", "true"),
                Param("Label", "string?", "The group heading text."),
                Param("Icon", "string?", "Icon name (IconNames) shown before the heading."),
                Param("ChildContent", "RenderFragment", "The nested <SidebarItem> children."),
            ],
        },
        new()
        {
            Name = "CommandPalette",
            Category = "Overlay",
            Description = "Modal command menu (⌘K) rendered through the overlay portal: a search combobox filtering a grouped listbox, driven by aria-activedescendant, with a configurable global Ctrl/Cmd hotkey. Pass a list of CommandItem.",
            Example = "<CommandPalette @bind-Open=\"open\" Items=\"commands\" />",
            Parameters =
            [
                Param("Open", "bool", "Open state (use @bind-Open)."),
                Param("Items", "IReadOnlyList<CommandItem>", "The available commands (Label, Action, optional Group/Icon/Keywords)."),
                Param("Placeholder", "string", "Search input placeholder.", "\"Type a command or search…\""),
                Param("EmptyText", "string", "Text shown when no command matches.", "\"No results\""),
                Param("Label", "string", "Accessible label for the palette dialog.", "\"Command palette\""),
                Param("HotKey", "string", "The character of the global hotkey (with Ctrl/Cmd).", "\"k\""),
                Param("EnableHotKey", "bool", "Registers the global Ctrl/Cmd+HotKey shortcut.", "true"),
            ],
        },
        new()
        {
            Name = "Table",
            Category = "Data display",
            Description = "Styled semantic table primitive (not the DataGrid); wrap native thead/tbody markup as ChildContent.",
            Example = "<Table Striped=\"true\" Hoverable=\"true\" Caption=\"Users\"><thead>...</thead><tbody>...</tbody></Table>",
            Parameters =
            [
                Param("Striped", "bool", "Shades alternate body rows.", "false"),
                Param("Hoverable", "bool", "Highlights the hovered row.", "false"),
                Param("StickyHeader", "bool", "Pins the thead while the container scrolls (pair with MaxHeight).", "false"),
                Param("Caption", "string?", "Optional table caption."),
                Param("MaxHeight", "string?", "CSS max-height of the scroll container (enables the sticky header)."),
                Param("Size", "Size", "Row density.", "Size.Medium"),
                Param("ChildContent", "RenderFragment", "The table markup (thead, tbody, rows, cells)."),
            ],
        },
    ];

    /// <summary>Finds a component by name (case-insensitive), or <see langword="null"/>.</summary>
    public static ComponentMetadata? Find(string name)
        => Components.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The full catalog as a document.</summary>
    public static ComponentCatalogDocument Document => new()
    {
        Version = Version,
        Components = Components,
    };

    /// <summary>Serializes the catalog to indented JSON (reflection-free).</summary>
    public static string ToJson()
        => JsonSerializer.Serialize(Document, CatalogJsonContext.Default.ComponentCatalogDocument);
}
