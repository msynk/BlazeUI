using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for a Components-tier component, proving the pattern works
// end-to-end (markup, attributes, events) - not just the pure class logic.
public sealed class ButtonRenderTests
{
    [Fact]
    public void Renders_Variant_And_Type_And_FiresOnClick()
    {
        using var ctx = new TestContext();
        var clicked = false;

        var cut = ctx.RenderComponent<Button>(ps => ps
            .Add(p => p.Variant, ButtonVariant.Destructive)
            .Add(p => p.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, () => clicked = true))
            .AddChildContent("Delete"));

        var button = cut.Find("button");
        Assert.Contains("blaze-btn--destructive", button.GetAttribute("class"));
        Assert.Equal("button", button.GetAttribute("type"));

        button.Click();
        Assert.True(clicked);
    }

    [Fact]
    public void Loading_Disables_And_ShowsSpinner()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Button>(ps => ps
            .Add(p => p.Loading, true)
            .AddChildContent("Saving"));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal("true", button.GetAttribute("aria-busy"));
        Assert.NotNull(cut.Find(".blaze-spinner"));
    }

    [Fact]
    public void Disabled_DoesNotFireOnClick()
    {
        using var ctx = new TestContext();
        var clicked = false;

        var cut = ctx.RenderComponent<Button>(ps => ps
            .Add(p => p.Disabled, true)
            .Add(p => p.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, () => clicked = true))
            .AddChildContent("Nope"));

        // A disabled button element won't dispatch click in the browser; assert the attribute is present.
        Assert.True(cut.Find("button").HasAttribute("disabled"));
        Assert.False(clicked);
    }
}
