using System.Reflection;
using System.Xml.Linq;
using BlazeUI.Icons;
using Xunit;

namespace BlazeUI.Icons.Tests;

public sealed class IconLibraryTests
{
    // Every kebab-case name declared on IconNames.
    private static IReadOnlyList<string> DeclaredNames() =>
    [
        .. typeof(IconNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f is { IsLiteral: true, IsInitOnly: false } && f.FieldType == typeof(string))
            .Select(f => (string)f.GetValue(null)!)
    ];

    [Fact]
    public void Names_AreNonEmpty_AndSorted()
    {
        Assert.NotEmpty(IconLibrary.Names);

        var sorted = IconLibrary.Names.Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(sorted, IconLibrary.Names);
    }

    [Fact]
    public void Library_HasGrownToASolidBaselineSet()
        => Assert.True(IconLibrary.Names.Count >= 50, $"Expected 50+ icons, found {IconLibrary.Names.Count}.");

    [Fact]
    public void IconNames_And_IconLibrary_AreExactlyInSync()
    {
        var declared = DeclaredNames().ToHashSet(StringComparer.Ordinal);
        var registered = IconLibrary.Names.ToHashSet(StringComparer.Ordinal);

        var missingFromLibrary = declared.Except(registered).Order(StringComparer.Ordinal).ToList();
        var orphanInLibrary = registered.Except(declared).Order(StringComparer.Ordinal).ToList();

        Assert.True(missingFromLibrary.Count == 0, $"IconNames without an IconLibrary entry: {string.Join(", ", missingFromLibrary)}.");
        Assert.True(orphanInLibrary.Count == 0, $"IconLibrary keys without an IconNames const: {string.Join(", ", orphanInLibrary)}.");
    }

    [Fact]
    public void EveryIcon_ParsesAsValidXml_WithAtLeastOneDrawableShape()
    {
        foreach (var name in IconLibrary.Names)
        {
            Assert.True(IconLibrary.TryGet(name, out var body));

            // Wrap the inner markup so it is a single, parseable XML fragment.
            var doc = XDocument.Parse($"<svg xmlns=\"http://www.w3.org/2000/svg\">{body}</svg>");
            Assert.True(doc.Root!.Elements().Any(), $"Icon '{name}' has no drawable child element.");
        }
    }

    [Fact]
    public void EveryName_ResolvesToNonEmptySvgBody()
    {
        foreach (var name in IconLibrary.Names)
        {
            Assert.True(IconLibrary.TryGet(name, out var body));
            Assert.False(string.IsNullOrWhiteSpace(body));
            Assert.Contains("<", body, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Lookup_IsCaseInsensitive()
    {
        Assert.True(IconLibrary.TryGet("CHECK", out var body));
        Assert.Equal(IconLibrary.TryGet("check", out var lower) ? lower : null, body);
    }

    [Fact]
    public void TryGet_UnknownName_ReturnsFalseAndEmpty()
    {
        Assert.False(IconLibrary.TryGet("not-a-real-icon", out var body));
        Assert.Equal(string.Empty, body);
    }

    [Fact]
    public void Contains_MatchesKnownAndUnknown()
    {
        Assert.True(IconLibrary.Contains(IconNames.Search));
        Assert.False(IconLibrary.Contains("nope"));
    }
}
