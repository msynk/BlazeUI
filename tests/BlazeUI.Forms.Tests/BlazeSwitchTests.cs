using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeSwitchTests
{
    private sealed class Model
    {
        public bool Enabled { get; set; }
    }

    private IRenderedComponent<BlazeSwitch> Render(BunitContext ctx, Model model, EditContext editContext)
        => ctx.Render<BlazeSwitch>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Enabled)
            .Add(p => p.ValueExpression, () => model.Enabled)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<bool>(this, v => model.Enabled = v))
            .AddChildContent("Notifications"));

    [Fact]
    public void Renders_SwitchRole_WithBoundState()
    {
        using var ctx = new BunitContext();
        var model = new Model { Enabled = true };
        var cut = Render(ctx, model, new EditContext(model));

        var button = cut.Find("button.blaze-switch");
        Assert.Equal("switch", button.GetAttribute("role"));
        Assert.Equal("true", button.GetAttribute("aria-checked"));
    }

    [Fact]
    public void Toggling_UpdatesBoundValue_AndMarksFieldModified()
    {
        using var ctx = new BunitContext();
        var model = new Model { Enabled = false };
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        cut.Find("button.blaze-switch").Click();

        Assert.True(model.Enabled);
        Assert.True(editContext.IsModified(editContext.Field(nameof(Model.Enabled))));
    }

    [Fact]
    public async Task ValidationError_MarksSwitchInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        Assert.DoesNotContain("is-invalid", cut.Find("button.blaze-switch").GetAttribute("class"));

        var store = new ValidationMessageStore(editContext);
        store.Add(editContext.Field(nameof(Model.Enabled)), "You must enable notifications.");
        // Raising the validation change re-renders subscribers, so it must run on the dispatcher.
        await cut.InvokeAsync(editContext.NotifyValidationStateChanged);

        var button = cut.Find("button.blaze-switch");
        Assert.Contains("is-invalid", button.GetAttribute("class"));
        Assert.Equal("true", button.GetAttribute("aria-invalid"));
    }
}
