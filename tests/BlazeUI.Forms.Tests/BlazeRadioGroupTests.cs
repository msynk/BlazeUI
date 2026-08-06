using BlazeUI.Components;
using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeRadioGroupTests
{
    private sealed class Model
    {
        public string? Plan { get; set; }
    }

    private static RenderFragment Options(params string[] values) => builder =>
    {
        foreach (var value in values)
        {
            builder.OpenComponent<Radio<string?>>(0);
            builder.AddComponentParameter(1, nameof(Radio<string>.Value), value);
            builder.AddComponentParameter(2, nameof(Radio<string>.ChildContent),
                (RenderFragment)(b => b.AddContent(0, value)));
            builder.CloseComponent();
        }
    };

    private IRenderedComponent<BlazeRadioGroup<string?>> Render(BunitContext ctx, Model model, EditContext editContext)
        => ctx.Render<BlazeRadioGroup<string?>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(g => g.Label, "Plan")
            .Add(g => g.ChildContent, Options("Free", "Pro"))
            .Add(g => g.Value, model.Plan)
            .Add(g => g.ValueExpression, () => model.Plan)
            .Add(g => g.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Plan = v)));

    [Fact]
    public void Renders_RadiogroupRole_WithBoundSelection()
    {
        using var ctx = new BunitContext();
        var model = new Model { Plan = "Pro" };
        var cut = Render(ctx, model, new EditContext(model));

        Assert.Equal("Plan", cut.Find("[role=radiogroup]").GetAttribute("aria-label"));

        var inputs = cut.FindAll("input[type=radio]");
        Assert.Equal(2, inputs.Count);
        Assert.False(inputs[0].HasAttribute("checked"));
        Assert.True(inputs[1].HasAttribute("checked"));
    }

    [Fact]
    public void SelectingRadio_UpdatesBoundValue_AndMarksFieldModified()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        cut.FindAll("input[type=radio]")[1].Change(true);

        Assert.Equal("Pro", model.Plan);
        Assert.True(editContext.IsModified(editContext.Field(nameof(Model.Plan))));
    }

    [Fact]
    public async Task ValidationError_MarksGroupInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        Assert.Null(cut.Find("[role=radiogroup]").GetAttribute("aria-invalid"));

        var store = new ValidationMessageStore(editContext);
        store.Add(editContext.Field(nameof(Model.Plan)), "Please choose a plan.");
        // Raising the validation change re-renders subscribers, so it must run on the dispatcher.
        await cut.InvokeAsync(editContext.NotifyValidationStateChanged);

        Assert.Equal("true", cut.Find("[role=radiogroup]").GetAttribute("aria-invalid"));
    }
}
