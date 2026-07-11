using BlazeUI.Components;
using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeInputTextTests
{
    private sealed class Model
    {
        public string? Name { get; set; }
    }

    private IRenderedComponent<BlazeInputText> Render(TestContext ctx, Model model, EditContext editContext)
        => ctx.RenderComponent<BlazeInputText>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Name)
            .Add(p => p.ValueExpression, () => model.Name)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Name = v)));

    [Fact]
    public void Renders_BoundValue_WithInputClass()
    {
        using var ctx = new TestContext();
        var model = new Model { Name = "Ada" };
        var cut = Render(ctx, model, new EditContext(model));

        var input = cut.Find("input");
        Assert.Contains("blaze-input", input.GetAttribute("class"));
        Assert.Equal("Ada", input.GetAttribute("value"));
    }

    [Fact]
    public void Typing_UpdatesBoundValue()
    {
        using var ctx = new TestContext();
        var model = new Model { Name = string.Empty };
        var cut = Render(ctx, model, new EditContext(model));

        cut.Find("input").Input("Grace");

        Assert.Equal("Grace", model.Name);
    }

    [Fact]
    public async Task ValidationError_MarksInputInvalid()
    {
        using var ctx = new TestContext();
        var model = new Model { Name = string.Empty };
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        Assert.DoesNotContain("is-invalid", cut.Find("input").GetAttribute("class"));

        var store = new ValidationMessageStore(editContext);
        store.Add(editContext.Field(nameof(Model.Name)), "Name is required.");
        // Raising the validation change re-renders subscribers, so it must run on the dispatcher.
        await cut.InvokeAsync(editContext.NotifyValidationStateChanged);

        var input = cut.Find("input");
        Assert.Contains("is-invalid", input.GetAttribute("class"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
    }
}
