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
        using var ctx = new BunitContext();

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Variant, variant)
            .AddChildContent("Message"));

        var alert = cut.Find(".blaze-alert");
        Assert.Contains(expectedClass, alert.GetAttribute("class"), StringComparison.Ordinal);
        Assert.Equal(expectedRole, alert.GetAttribute("role"));
    }

    [Fact]
    public void Title_And_Body_Render()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Title, "Saved")
            .AddChildContent("All good"));

        Assert.Equal("Saved", cut.Find(".blaze-alert__title").TextContent);
        Assert.Contains("All good", cut.Find(".blaze-alert__body").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void NotDismissible_HasNoCloseButton()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Alert>(ps => ps.AddChildContent("x"));

        Assert.Empty(cut.FindAll(".blaze-alert__close"));
    }

    [Fact]
    public void Dismiss_RemovesAlert_AndRaisesCallback()
    {
        using var ctx = new BunitContext();
        var dismissed = false;

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .Add(a => a.OnDismiss, Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => dismissed = true))
            .AddChildContent("Bye"));

        cut.Find(".blaze-alert__close").Click();

        Assert.Empty(cut.FindAll(".blaze-alert"));
        Assert.True(dismissed);
    }

    [Fact]
    public void VisibleFalse_RendersNothing()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Visible, false)
            .AddChildContent("Hidden"));

        Assert.Empty(cut.FindAll(".blaze-alert"));
    }

    [Fact]
    public void Controlled_Dismiss_RaisesVisibleChanged_InsteadOfHidingLocally()
    {
        using var ctx = new BunitContext();
        var visible = true;

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .Add(a => a.Visible, visible)
            .Add(a => a.VisibleChanged, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<bool>(this, v => visible = v))
            .AddChildContent("Bye"));

        cut.Find(".blaze-alert__close").Click();

        // The owner was told to hide it; the alert itself waits for the parameter.
        Assert.False(visible);
        Assert.NotEmpty(cut.FindAll(".blaze-alert"));

        cut.Render(ps => ps.Add(a => a.Visible, visible));
        Assert.Empty(cut.FindAll(".blaze-alert"));
    }

    [Fact]
    public void Uncontrolled_Alert_ReShows_WhenVisibleTogglesFalseToTrue()
    {
        using var ctx = new BunitContext();

        // No VisibleChanged binding: dismissal is handled locally.
        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .AddChildContent("Transient"));

        cut.Find(".blaze-alert__close").Click();
        Assert.Empty(cut.FindAll(".blaze-alert"));

        // Toggling the Visible parameter false -> true resets the dismissal.
        cut.Render(ps => ps.Add(a => a.Visible, false));
        cut.Render(ps => ps.Add(a => a.Visible, true));

        Assert.NotEmpty(cut.FindAll(".blaze-alert"));
    }

    [Fact]
    public void Uncontrolled_Dismiss_Persists_WhileVisibleStaysTrue()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .AddChildContent("Transient"));

        cut.Find(".blaze-alert__close").Click();

        // Re-rendering with Visible still true (no false -> true transition)
        // must not resurrect the dismissed alert.
        cut.Render(ps => ps.Add(a => a.Visible, true));

        Assert.Empty(cut.FindAll(".blaze-alert"));
    }

    [Fact]
    public void Controlled_Alert_CanBeReshown_AfterDismiss()
    {
        using var ctx = new BunitContext();
        var visible = true;

        var cut = ctx.Render<Alert>(ps => ps
            .Add(a => a.Dismissible, true)
            .Add(a => a.Visible, visible)
            .Add(a => a.VisibleChanged, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<bool>(this, v => visible = v))
            .AddChildContent("Again"));

        cut.Find(".blaze-alert__close").Click();
        cut.Render(ps => ps.Add(a => a.Visible, false));
        Assert.Empty(cut.FindAll(".blaze-alert"));

        cut.Render(ps => ps.Add(a => a.Visible, true));
        Assert.NotEmpty(cut.FindAll(".blaze-alert"));
    }
}
