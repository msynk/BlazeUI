using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeTextareaTests
{
    private sealed class Model
    {
        public string? Bio { get; set; }
    }

    private IRenderedComponent<BlazeTextarea> Render(BunitContext ctx, Model model, EditContext editContext)
        => ctx.Render<BlazeTextarea>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Bio)
            .Add(p => p.ValueExpression, () => model.Bio)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Bio = v)));

    [Fact]
    public void Renders_BoundValue_WithTextareaClass()
    {
        using var ctx = new BunitContext();
        var model = new Model { Bio = "Hello" };
        var cut = Render(ctx, model, new EditContext(model));

        var textarea = cut.Find("textarea");
        Assert.Contains("blaze-textarea", textarea.GetAttribute("class"));
        Assert.Equal("Hello", textarea.GetAttribute("value"));
    }

    [Fact]
    public void Typing_UpdatesBoundValue_AndMarksFieldModified()
    {
        using var ctx = new BunitContext();
        var model = new Model { Bio = string.Empty };
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        cut.Find("textarea").Input("Grace");

        Assert.Equal("Grace", model.Bio);
        Assert.True(editContext.IsModified(editContext.Field(nameof(Model.Bio))));
    }

    [Fact]
    public async Task ValidationError_MarksTextareaInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model { Bio = string.Empty };
        var editContext = new EditContext(model);
        var cut = Render(ctx, model, editContext);

        Assert.DoesNotContain("is-invalid", cut.Find("textarea").GetAttribute("class"));

        var store = new ValidationMessageStore(editContext);
        store.Add(editContext.Field(nameof(Model.Bio)), "Bio is required.");
        // Raising the validation change re-renders subscribers, so it must run on the dispatcher.
        await cut.InvokeAsync(editContext.NotifyValidationStateChanged);

        var textarea = cut.Find("textarea");
        Assert.Contains("is-invalid", textarea.GetAttribute("class"));
        Assert.Equal("true", textarea.GetAttribute("aria-invalid"));
    }
}
