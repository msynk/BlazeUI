using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeInputNumberTests
{
    private sealed class Model
    {
        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public double? Rating { get; set; }
    }

    [Fact]
    public void Renders_NumberInput_WithBoundValue()
    {
        using var ctx = new BunitContext();
        var model = new Model { Quantity = 3 };
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeInputNumber<int>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Quantity)
            .Add(p => p.ValueExpression, () => model.Quantity)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<int>(this, v => model.Quantity = v)));

        var input = cut.Find("input");
        Assert.Equal("number", input.GetAttribute("type"));
        Assert.Contains("blaze-input", input.GetAttribute("class"));
        Assert.Equal("3", input.GetAttribute("value"));
    }

    [Fact]
    public void Renders_Decimal_WithInvariantFormatting()
    {
        using var ctx = new BunitContext();
        var model = new Model { Price = 12.5m };
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeInputNumber<decimal>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Price)
            .Add(p => p.ValueExpression, () => model.Price)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<decimal>(this, v => model.Price = v)));

        Assert.Equal("12.5", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void Typing_UpdatesBoundValue_AndMarksFieldModified()
    {
        using var ctx = new BunitContext();
        var model = new Model();
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeInputNumber<int>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Quantity)
            .Add(p => p.ValueExpression, () => model.Quantity)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<int>(this, v => model.Quantity = v)));

        cut.Find("input").Input("42");

        Assert.Equal(42, model.Quantity);
        Assert.True(editContext.IsModified(editContext.Field(nameof(Model.Quantity))));
    }

    [Fact]
    public void Typing_NonNumericText_ReportsFieldError_AndMarksInputInvalid()
    {
        using var ctx = new BunitContext();
        var model = new Model { Quantity = 5 };
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeInputNumber<int>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Quantity)
            .Add(p => p.ValueExpression, () => model.Quantity)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<int>(this, v => model.Quantity = v)));

        cut.Find("input").Input("abc");

        var messages = editContext.GetValidationMessages(editContext.Field(nameof(Model.Quantity)));
        Assert.Equal("The Quantity field must be a number.", Assert.Single(messages));
        Assert.Equal(5, model.Quantity); // the bound value is untouched by a failed parse

        var input = cut.Find("input");
        Assert.Contains("is-invalid", input.GetAttribute("class"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
    }

    [Fact]
    public void ClearingNullableInput_SetsBoundValueToNull()
    {
        using var ctx = new BunitContext();
        var model = new Model { Rating = 4.5 };
        var editContext = new EditContext(model);

        var cut = ctx.Render<BlazeInputNumber<double?>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(p => p.Value, model.Rating)
            .Add(p => p.ValueExpression, () => model.Rating)
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<double?>(this, v => model.Rating = v)));

        cut.Find("input").Input(string.Empty);

        Assert.Null(model.Rating);
        Assert.Empty(editContext.GetValidationMessages(editContext.Field(nameof(Model.Rating))));
    }

    [Fact]
    public void UnsupportedValueType_ThrowsAtTypeInitialization()
    {
        var ex = Assert.Throws<TypeInitializationException>(() =>
        {
            _ = new BlazeInputNumber<bool>();
        });

        var inner = Assert.IsType<InvalidOperationException>(ex.InnerException);
        Assert.Contains("not a supported numeric type", inner.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SupportedValueTypes_Construct()
    {
        // The static constructor accepts every documented numeric type (and nullables).
        _ = new BlazeInputNumber<int>();
        _ = new BlazeInputNumber<long>();
        _ = new BlazeInputNumber<short>();
        _ = new BlazeInputNumber<float>();
        _ = new BlazeInputNumber<double>();
        _ = new BlazeInputNumber<decimal>();
        _ = new BlazeInputNumber<int?>();
        _ = new BlazeInputNumber<decimal?>();
    }
}
