using System.Text.Json;

namespace BlazeUI.CodeGen;

/// <summary>
/// The curated, machine-readable catalog of BlazeUI components. Exposed so tooling
/// and LLM-driven code generation can discover the API reliably and consistently.
/// </summary>
public static class ComponentCatalog
{
    /// <summary>The catalog content version.</summary>
    public const string Version = "0.1.0";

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
                Param("Placeholder", "string?", "Placeholder text."),
                Param("Disabled", "bool", "Disables the input.", "false"),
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
                Param("Disabled", "bool", "Disables the checkbox.", "false"),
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
                Param("Items", "IReadOnlyList<TValue>", "Available options.", required: true),
                Param("Value", "TValue?", "Selected value (use @bind-Value)."),
                Param("Placeholder", "string?", "Empty-selection placeholder."),
                Param("Size", "Size", "Control size.", "Size.Medium"),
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
                Param("ChildContent", "RenderFragment", "The <AccordionItem> sections."),
            ],
        },
        new()
        {
            Name = "BarChart",
            Category = "Charts",
            Description = "Native SVG bar chart (no JavaScript) with nice axis ticks.",
            Example = "<BarChart Values=\"data\" Labels=\"months\" Title=\"Revenue\" />",
            Parameters =
            [
                Param("Values", "IReadOnlyList<double>", "Bar values.", required: true),
                Param("Labels", "IReadOnlyList<string>?", "X-axis labels."),
                Param("Title", "string?", "Accessible title."),
                Param("Height", "int", "SVG view height.", "240"),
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
