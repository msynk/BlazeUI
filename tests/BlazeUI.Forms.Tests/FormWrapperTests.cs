using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class FormWrapperTests
{
    private sealed class Model
    {
        public bool Agree { get; set; }

        public string? Role { get; set; }
    }

    [Fact]
    public void BlazeCheckbox_Toggling_UpdatesBoundValue()
    {
        using var ctx = new TestContext();
        var model = new Model { Agree = false };
        var editContext = new EditContext(model);

        var cut = ctx.RenderComponent<BlazeCheckbox>(ps => ps
            .AddCascadingValue(editContext)
            .Add(c => c.Value, model.Agree)
            .Add(c => c.ValueExpression, () => model.Agree)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<bool>(this, v => model.Agree = v))
            .AddChildContent("Accept"));

        cut.Find("input[type=checkbox]").Change(true);

        Assert.True(model.Agree);
    }

    [Fact]
    public void BlazeSelect_Choosing_UpdatesBoundValue()
    {
        using var ctx = new TestContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = ctx.RenderComponent<BlazeSelect<string?>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(s => s.Items, new string?[] { "A", "B", "C" })
            .Add(s => s.Value, model.Role)
            .Add(s => s.ValueExpression, () => model.Role)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Role = v)));

        cut.Find("select").Change("1"); // index 1 -> "B"

        Assert.Equal("B", model.Role);
    }

    [Fact]
    public async Task BlazeSelect_ValidationError_MarksSelectInvalid()
    {
        using var ctx = new TestContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = ctx.RenderComponent<BlazeSelect<string?>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(s => s.Items, new string?[] { "A", "B" })
            .Add(s => s.Value, model.Role)
            .Add(s => s.ValueExpression, () => model.Role)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Role = v)));

        Assert.DoesNotContain("is-invalid", cut.Find("select").GetAttribute("class"));

        var store = new ValidationMessageStore(editContext);
        store.Add(editContext.Field(nameof(Model.Role)), "Please choose a role.");
        await cut.InvokeAsync(editContext.NotifyValidationStateChanged);

        Assert.Contains("is-invalid", cut.Find("select").GetAttribute("class"), StringComparison.Ordinal);
    }
}
