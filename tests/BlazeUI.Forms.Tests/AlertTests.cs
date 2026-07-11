using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class AlertTests
{
    [Theory]
    [InlineData(AlertVariant.Info, "blaze-alert--info", "status")]
    [InlineData(AlertVariant.Success, "blaze-alert--success", "status")]
    [InlineData(AlertVariant.Warning, "blaze-alert--warning", "alert")]
    [InlineData(AlertVariant.Danger, "blaze-alert--danger", "alert")]
    public void Variant_SetsClass_AndAriaRole(AlertVariant variant, string expectedClass, string expectedRole)
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Alert>(ps => ps
            .Add(a => a.Variant, variant)
            .AddChildContent("Message"));

        var alert = cut.Find(".blaze-alert");
        Assert.Contains(expectedClass, alert.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal(expectedRole, alert.GetAttribute("role"));
    }

    [Fact]
    public void Title_And_Body_Render()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Alert>(ps => ps
            .Add(a => a.Title, "Saved")
            .AddChildContent("All good"));

        Assert.Equal("Saved", cut.Find(".blaze-alert__title").TextContent);
        Assert.Contains("All good", cut.Find(".blaze-alert__body").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NotDismissible_HasNoCloseButton()
    {
        using var ctx = new TestContext();

        var cut = ctx.RenderComponent<Alert>(ps => ps.AddChildContent("x"));

        Assert.Empty(cut.FindAll(".blaze-alert__close"));
    }

    [Fact]
    public void Dismiss_RemovesAlert_AndRaisesCallback()
    {
        using var ctx = new TestContext();
        var dismissed = false;

        var cut = ctx.RenderComponent<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .Add(a => a.OnDismiss, Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => dismissed = true))
            .AddChildContent("Bye"));

        cut.Find(".blaze-alert__close").Click();

        Assert.Empty(cut.FindAll(".blaze-alert"));
        Assert.True(dismissed);
    }
}
