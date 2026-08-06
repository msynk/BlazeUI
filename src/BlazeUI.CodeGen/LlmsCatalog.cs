using System.Text;

namespace BlazeUI.CodeGen;

/// <summary>
/// Derives the static <c>llms.txt</c> / <c>llms-full.txt</c> documentation from the
/// <see cref="ComponentCatalog"/> so the LLM-facing docs can never silently drift from
/// the real API. Pure, read-only projection of the catalog - it changes no existing behavior.
/// </summary>
public static class LlmsCatalog
{
    private const string Summary =
        "BlazeUI is a cohesive, opinionated UI platform for Blazor (.NET). "
        + "It ships accessible, WAI-ARIA components, forms, a data grid, native SVG charts, "
        + "motion and tooling - all sharing one API style, one design-token theming system "
        + "and a machine-readable component catalog.";

    private const string Intro =
        "Every component is keyboard-accessible and themed through `--blaze-*` CSS custom "
        + "properties (light, dark, AMOLED and high-contrast themes ship in the box). "
        + "The list below is generated from the component catalog; each entry gives a one-line "
        + "description and its key parameters. See llms-full.txt for the complete parameter tables.";

    /// <summary>Builds the concise <c>llms.txt</c> body.</summary>
    public static string BuildLlmsTxt()
    {
        var sb = new StringBuilder();
        sb.Append("# BlazeUI\n\n");
        sb.Append("> ").Append(Summary).Append("\n\n");
        sb.Append(Intro).Append("\n\n");
        sb.Append("Catalog version: ").Append(ComponentCatalog.Version).Append('\n');
        sb.Append("Component count: ").Append(ComponentCatalog.Components.Count).Append("\n\n");

        foreach (var group in GroupedByCategory())
        {
            sb.Append("## ").Append(group.Key).Append('\n');
            foreach (var component in group)
            {
                sb.Append("- **").Append(component.Name).Append("**: ").Append(component.Description);
                var keyParams = KeyParameters(component);
                if (keyParams.Count > 0)
                {
                    sb.Append(" Key params: ").Append(string.Join(", ", keyParams)).Append('.');
                }

                sb.Append('\n');
            }

            sb.Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>Builds the detailed <c>llms-full.txt</c> body with full parameter tables.</summary>
    public static string BuildLlmsFullTxt()
    {
        var sb = new StringBuilder();
        sb.Append("# BlazeUI - full component reference\n\n");
        sb.Append("> ").Append(Summary).Append("\n\n");
        sb.Append("Catalog version: ").Append(ComponentCatalog.Version).Append('\n');
        sb.Append("Component count: ").Append(ComponentCatalog.Components.Count).Append("\n\n");

        foreach (var group in GroupedByCategory())
        {
            sb.Append("## ").Append(group.Key).Append("\n\n");
            foreach (var component in group)
            {
                sb.Append("### ").Append(component.Name).Append("\n\n");
                sb.Append(component.Description).Append("\n\n");
                if (!string.IsNullOrWhiteSpace(component.Example))
                {
                    sb.Append("Example: `").Append(component.Example).Append("`\n\n");
                }

                if (component.Parameters.Count > 0)
                {
                    sb.Append("Parameters:\n");
                    foreach (var p in component.Parameters)
                    {
                        sb.Append("- `").Append(p.Name).Append("` (").Append(p.Type).Append(')');
                        if (p.Required)
                        {
                            sb.Append(" [required]");
                        }
                        else if (!string.IsNullOrWhiteSpace(p.Default))
                        {
                            sb.Append(" [default: ").Append(p.Default).Append(']');
                        }

                        if (!string.IsNullOrWhiteSpace(p.Description))
                        {
                            sb.Append(" - ").Append(p.Description);
                        }

                        sb.Append('\n');
                    }

                    sb.Append('\n');
                }
            }
        }

        return sb.ToString();
    }

    // Groups components by category, preserving first-seen category order and the
    // catalog's component order within each category.
    private static IEnumerable<IGrouping<string, ComponentMetadata>> GroupedByCategory()
        => ComponentCatalog.Components.GroupBy(c => c.Category);

    // The most useful parameters to surface in the concise list: required ones first,
    // then the remaining content-bearing ones, capped so the line stays scannable.
    private static IReadOnlyList<string> KeyParameters(ComponentMetadata component)
    {
        var required = component.Parameters.Where(p => p.Required).Select(p => p.Name);
        var rest = component.Parameters.Where(p => !p.Required).Select(p => p.Name);
        return [.. required.Concat(rest).Take(6)];
    }
}
