using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Xunit;

namespace BlazeUI.Forms.Tests;

// Covers BlazeSelect's string parsing (the InputSelect-style
// TryParseValueFromString path used by CurrentValueAsString).
public sealed class BlazeSelectParsingTests
{
    public enum Fruit
    {
        Apple,
        Banana,
    }

    private sealed class Model
    {
        public int Number { get; set; }
    }

    // Exposes the protected parsing members for testing.
    private sealed class ParsableSelect<TValue> : BlazeSelect<TValue>
    {
        public bool Parse(string? value, out TValue? result, out string? error)
            => TryParseValueFromString(value, out result, out error);

        public void SetValueAsString(string? value) => CurrentValueAsString = value;
    }

    [Fact]
    public void Parse_String_RoundTrips()
    {
        var select = new ParsableSelect<string?>();

        Assert.True(select.Parse("hello", out var result, out var error));
        Assert.Equal("hello", result);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_Int_Converts()
    {
        var select = new ParsableSelect<int>();

        Assert.True(select.Parse("42", out var result, out var error));
        Assert.Equal(42, result);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_Enum_ConvertsByName()
    {
        var select = new ParsableSelect<Fruit>();

        Assert.True(select.Parse(nameof(Fruit.Banana), out var result, out var error));
        Assert.Equal(Fruit.Banana, result);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_NullableInt_EmptyString_YieldsNull()
    {
        var select = new ParsableSelect<int?>();

        Assert.True(select.Parse(string.Empty, out var result, out var error));
        Assert.Null(result);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_NullableInt_Converts()
    {
        var select = new ParsableSelect<int?>();

        Assert.True(select.Parse("7", out var result, out var error));
        Assert.Equal(7, result);
        Assert.Null(error);
    }

    [Fact]
    public void Parse_Invalid_ReturnsFalse_WithValidationMessage_InsteadOfThrowing()
    {
        var select = new ParsableSelect<int>();

        Assert.False(select.Parse("not-a-number", out _, out var error));
        Assert.NotNull(error);
        Assert.Contains("is not valid", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SettingCurrentValueAsString_Invalid_ReportsFieldError()
    {
        using var ctx = new BunitContext();
        var model = new Model { Number = 5 };
        var editContext = new EditContext(model);

        var cut = ctx.Render<ParsableSelect<int>>(ps => ps
            .AddCascadingValue(editContext)
            .Add(s => s.Items, new[] { 1, 2, 5 })
            .Add(s => s.Value, model.Number)
            .Add(s => s.ValueExpression, () => model.Number)
            .Add(s => s.ValueChanged, EventCallback.Factory.Create<int>(this, v => model.Number = v)));

        await cut.InvokeAsync(() => cut.Instance.SetValueAsString("bogus"));

        var messages = editContext.GetValidationMessages(editContext.Field(nameof(Model.Number)));
        Assert.Equal("The Number field is not valid.", Assert.Single(messages));
        Assert.Equal(5, model.Number); // the bound value is untouched by a failed parse
        Assert.Contains("is-invalid", cut.Find("select").GetAttribute("class"), StringComparison.Ordinal);
    }
}
