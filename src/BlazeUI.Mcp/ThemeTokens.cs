using System.Text.RegularExpressions;

namespace BlazeUI.Mcp;

/// <summary>
/// Parses the BlazeUI design-token CSS (<c>blazeui-tokens.css</c>) into a
/// structured list of tokens. Read-only projection: the CSS remains the single
/// source of truth.
/// </summary>
internal static partial class ThemeTokens
{
    /// <summary>The registry source path of the token stylesheet.</summary>
    public const string SourcePath = "src/BlazeUI.Themes/wwwroot/blazeui-tokens.css";

    /// <summary>The theme modes BlazeUI ships (selected via <c>[data-blaze-theme]</c>).</summary>
    public static readonly IReadOnlyList<string> Modes =
    [
        "light (default)",
        "dark",
        "amoled",
        "high-contrast",
        "system (no attribute; follows the OS prefers-color-scheme)",
    ];

    // A single "--name: value;" custom-property declaration.
    [GeneratedRegex(@"(--blaze-[a-z0-9-]+)\s*:\s*([^;]+);", RegexOptions.IgnoreCase)]
    private static partial Regex DeclarationRegex();

    /// <summary>
    /// Extracts the token set from the light (<c>:root</c>) block - the canonical
    /// list of token names, with each name mapped to a short purpose. Values come
    /// from the light theme; every mode redefines the same names.
    /// </summary>
    public static IReadOnlyList<ThemeToken> Parse(string css)
    {
        ArgumentNullException.ThrowIfNull(css);

        // Only the first (light/:root) block is scanned so each token appears once.
        var end = css.IndexOf('}', StringComparison.Ordinal);
        var lightBlock = end >= 0 ? css[..end] : css;

        var tokens = new List<ThemeToken>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in DeclarationRegex().Matches(lightBlock))
        {
            var name = m.Groups[1].Value.Trim();
            if (!seen.Add(name))
            {
                continue;
            }

            tokens.Add(new ThemeToken
            {
                Name = name,
                Value = m.Groups[2].Value.Trim(),
                Purpose = PurposeOf(name),
            });
        }

        return tokens;
    }

    // Human-readable intent per token, matched most-specific suffix first.
    private static string PurposeOf(string name)
    {
        var chart = ChartRegex().Match(name);
        if (chart.Success)
        {
            return $"Categorical chart series color {chart.Groups[1].Value}";
        }

        return name switch
        {
            "--blaze-color-bg" => "Page background",
            "--blaze-color-fg" => "Primary foreground / text",
            "--blaze-color-surface-hover" => "Raised surface hover state",
            "--blaze-color-surface" => "Raised surface background (cards, popovers)",
            "--blaze-color-border" => "Default border color",
            "--blaze-color-muted" => "Muted / secondary text",
            "--blaze-color-accent-contrast" => "Text / icon color on the accent",
            "--blaze-color-accent-hover" => "Accent hover state",
            "--blaze-color-accent" => "Primary accent / brand color",
            "--blaze-color-danger-contrast" => "Text / icon color on danger",
            "--blaze-color-danger-hover" => "Danger hover state",
            "--blaze-color-danger" => "Destructive / error color",
            "--blaze-color-success-contrast" => "Text / icon color on success",
            "--blaze-color-success" => "Success / positive color",
            "--blaze-color-warning-contrast" => "Text / icon color on warning",
            "--blaze-color-warning" => "Warning / caution color",
            "--blaze-color-popover" => "Popover / overlay surface background",
            "--blaze-shadow-popover" => "Popover / overlay elevation shadow",
            "--blaze-focus-ring" => "Keyboard focus-ring color",
            "--blaze-radius-sm" => "Small corner radius",
            "--blaze-radius" => "Default corner radius",
            "--blaze-font-sans" => "Default sans-serif font stack",
            _ => "Design token",
        };
    }

    [GeneratedRegex(@"^--blaze-chart-(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex ChartRegex();
}
