using BlazeUI.Components;
using Bunit;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render tests for the Progress bar from BlazeUI.Components.
public sealed class ProgressTests
{
    [Fact]
    public void Progress_RendersProgressbarRole_WithValueSemantics()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Progress>(ps => ps
            .Add(p => p.Value, 40d)
            .Add(p => p.Label, "Upload"));

        var bar = cut.Find("[role=progressbar]");
        Assert.Equal("0", bar.GetAttribute("aria-valuemin"));
        Assert.Equal("100", bar.GetAttribute("aria-valuemax"));
        Assert.Equal("40", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("Upload", bar.GetAttribute("aria-label"));
    }

    [Fact]
    public void Progress_SetsBarWidth_FromValueAndMax()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Progress>(ps => ps
            .Add(p => p.Value, 5d)
            .Add(p => p.Max, 20d));

        var bar = cut.Find("[role=progressbar]");
        Assert.Equal("5", bar.GetAttribute("aria-valuenow"));
        Assert.Equal("20", bar.GetAttribute("aria-valuemax"));
        Assert.Contains("width: 25%", cut.Find(".blaze-progress__bar").GetAttribute("style"), StringComparison.Ordinal);
    }

    [Fact]
    public void Progress_ClampsValue_ToMax()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Progress>(ps => ps.Add(p => p.Value, 150d));

        Assert.Equal("100", cut.Find("[role=progressbar]").GetAttribute("aria-valuenow"));
        Assert.Contains("width: 100%", cut.Find(".blaze-progress__bar").GetAttribute("style"), StringComparison.Ordinal);
    }

    [Fact]
    public void Progress_NullValue_IsIndeterminate_AndOmitsValueNow()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Progress>();

        var bar = cut.Find("[role=progressbar]");
        Assert.False(bar.HasAttribute("aria-valuenow"));
        Assert.Contains("is-indeterminate", bar.GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void Progress_IndeterminateFlag_WinsOverValue()
    {
        using var ctx = new BunitContext();

        var cut = ctx.Render<Progress>(ps => ps
            .Add(p => p.Value, 60d)
            .Add(p => p.Indeterminate, true));

        var bar = cut.Find("[role=progressbar]");
        Assert.False(bar.HasAttribute("aria-valuenow"));
        Assert.Contains("is-indeterminate", bar.GetAttribute("class"), StringComparison.Ordinal);
    }
}
