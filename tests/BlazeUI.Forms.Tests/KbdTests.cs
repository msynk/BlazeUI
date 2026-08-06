using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Kbd key hint from BlazeUI.Components.
public sealed class KbdTests
{
    [Fact]
    public void Kbd_RendersSemanticElement_WithContent()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Kbd>(ps => ps.AddChildContent("Ctrl"));

        var kbd = cut.Find("kbd.blaze-kbd");
        Assert.Equal("Ctrl", kbd.TextContent);
    }

    [Fact]
    public void Kbd_AppendsCustomClass_AndSplatsAttributes()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Kbd>(ps => ps
            .Add(k => k.Class, "my-kbd")
            .AddUnmatched("title", "Control key")
            .AddChildContent("Ctrl"));

        var kbd = cut.Find("kbd");
        Assert.Contains("my-kbd", kbd.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal("Control key", kbd.GetAttribute("title"));
    }
}
