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

        public string? Name { get; set; }

        public string? Bio { get; set; }

        public int Quantity { get; set; }

        public bool Enabled { get; set; }
    }

    [Fact]
    public void BlazeCheckbox_Toggling_UpdatesBoundValue()
    {
        using var ctx = new BunitContext();
        var model = new Model { Agree = false };
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeCheckbox>(ps => ps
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
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeSelect<string?>>(ps => ps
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
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeSelect<string?>>(ps => ps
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

    // Standalone usage (no EditForm/EditContext): InputBase supports it as long
    // as ValueExpression is provided, so the wrappers must not dereference a
    // null EditContext. Each test simply must render without throwing and stay
    // in the non-invalid state.

    [Fact]
    public void BlazeSelect_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeSelect<string?>>(ps => ps
            .Add(s => s.Items, new string?[] { "A", "B" })
            .Add(s => s.Value, model.Role)
            .Add(s => s.ValueExpression, () => model.Role)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Role = v)));

        Assert.DoesNotContain("is-invalid", cut.Find("select").GetAttribute("class"), StringComparison.Ordinal);

        cut.Find("select").Change("1"); // index 1 -> "B"
        Assert.Equal("B", model.Role);
    }

    [Fact]
    public void BlazeInputText_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeInputText>(ps => ps
            .Add(i => i.Value, model.Name)
            .Add(i => i.ValueExpression, () => model.Name)
            .Add(i => i.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Name = v)));

        Assert.DoesNotContain("is-invalid", cut.Find("input").GetAttribute("class"), StringComparison.Ordinal);

        cut.Find("input").Input("Blaze");
        Assert.Equal("Blaze", model.Name);
    }

    [Fact]
    public void BlazeTextarea_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeTextarea>(ps => ps
            .Add(t => t.Value, model.Bio)
            .Add(t => t.ValueExpression, () => model.Bio)
            .Add(t => t.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Bio = v)));

        Assert.DoesNotContain("is-invalid", cut.Find("textarea").GetAttribute("class"), StringComparison.Ordinal);

        cut.Find("textarea").Input("Hello");
        Assert.Equal("Hello", model.Bio);
    }

    [Fact]
    public void BlazeInputNumber_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeInputNumber<int>>(ps => ps
            .Add(n => n.Value, model.Quantity)
            .Add(n => n.ValueExpression, () => model.Quantity)
            .Add(n => n.ValueChanged, EventCallback.Factory.Create<int>(this, v => model.Quantity = v)));

        Assert.DoesNotContain("is-invalid", cut.Find("input").GetAttribute("class"), StringComparison.Ordinal);

        cut.Find("input").Input("7");
        Assert.Equal(7, model.Quantity);
    }

    [Fact]
    public void BlazeSwitch_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeSwitch>(ps => ps
            .Add(s => s.Value, model.Enabled)
            .Add(s => s.ValueExpression, () => model.Enabled)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<bool>(this, v => model.Enabled = v))
            .AddChildContent("Notifications"));

        Assert.DoesNotContain("is-invalid", cut.Find("button.blaze-switch").GetAttribute("class"), StringComparison.Ordinal);

        cut.Find("button.blaze-switch").Click();
        Assert.True(model.Enabled);
    }

    [Fact]
    public void BlazeRadioGroup_WithoutEditForm_RendersAndBinds()
    {
        using var ctx = new BunitContext();
        var model = new Model();

        var cut = ctx.Render<BlazeRadioGroup<string?>>(ps => ps
            .Add(g => g.Label, "Role")
            .Add(g => g.Value, model.Role)
            .Add(g => g.ValueExpression, () => model.Role)
            .Add(g => g.ValueChanged, EventCallback.Factory.Create<string?>(this, v => model.Role = v))
            .AddChildContent<BlazeUI.Components.Radio<string?>>(rps => rps
                .Add(r => r.Value, "admin")
                .AddChildContent("Admin")));

        Assert.Null(cut.Find("[role=radiogroup]").GetAttribute("aria-invalid"));

        cut.Find("input[type=radio]").Change(true);
        Assert.Equal("admin", model.Role);
    }
}
