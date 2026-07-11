using System.Collections.Frozen;

namespace BlazeUI.Icons;

/// <summary>
/// The built-in icon set. Each entry is the inner SVG markup for a 24×24
/// stroke-based icon (rendered by <see cref="Icon"/> with <c>stroke="currentColor"</c>).
/// </summary>
public static class IconLibrary
{
    private static readonly FrozenDictionary<string, string> Icons = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [IconNames.Check] = """<path d="M20 6 9 17l-5-5"/>""",
        [IconNames.X] = """<path d="M18 6 6 18"/><path d="m6 6 12 12"/>""",
        [IconNames.Plus] = """<path d="M5 12h14"/><path d="M12 5v14"/>""",
        [IconNames.Minus] = """<path d="M5 12h14"/>""",
        [IconNames.Search] = """<circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/>""",
        [IconNames.ChevronDown] = """<path d="m6 9 6 6 6-6"/>""",
        [IconNames.ChevronUp] = """<path d="m18 15-6-6-6 6"/>""",
        [IconNames.ChevronLeft] = """<path d="m15 18-6-6 6-6"/>""",
        [IconNames.ChevronRight] = """<path d="m9 18 6-6-6-6"/>""",
        [IconNames.ArrowRight] = """<path d="M5 12h14"/><path d="m12 5 7 7-7 7"/>""",
        [IconNames.User] = """<path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>""",
        [IconNames.Trash] = """<path d="M3 6h18"/><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6"/><path d="M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/><line x1="10" x2="10" y1="11" y2="17"/><line x1="14" x2="14" y1="11" y2="17"/>""",
        [IconNames.Bell] = """<path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/>""",
        [IconNames.Heart] = """<path d="M19 14c1.49-1.46 3-3.21 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.76 0-3 .5-4.5 2-1.5-1.5-2.74-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4.05 3 5.5l7 7Z"/>""",
        [IconNames.Sun] = """<circle cx="12" cy="12" r="4"/><path d="M12 2v2"/><path d="M12 20v2"/><path d="m4.93 4.93 1.41 1.41"/><path d="m17.66 17.66 1.41 1.41"/><path d="M2 12h2"/><path d="M20 12h2"/><path d="m6.34 17.66-1.41 1.41"/><path d="m19.07 4.93-1.41 1.41"/>""",
        [IconNames.Moon] = """<path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/>""",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>All available icon names, sorted.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. Icons.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Whether an icon with the given name exists.</summary>
    public static bool Contains(string name) => Icons.ContainsKey(name);

    /// <summary>Tries to get the inner SVG markup for an icon.</summary>
    public static bool TryGet(string name, out string body)
    {
        if (name is not null && Icons.TryGetValue(name, out var found))
        {
            body = found;
            return true;
        }

        body = string.Empty;
        return false;
    }
}
