using BlazeUI.Icons;
using Xunit;

namespace BlazeUI.Icons.Tests;

public sealed class IconLibraryTests
{
    [Fact]
    public void Names_AreNonEmpty_AndSorted()
    {
        Assert.NotEmpty(IconLibrary.Names);

        var sorted = IconLibrary.Names.Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(sorted, IconLibrary.Names);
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
