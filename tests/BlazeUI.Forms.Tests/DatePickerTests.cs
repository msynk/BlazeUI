using System.Globalization;
using BlazeUI.Components;
using BlazeUI.Core.Dismiss;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class DatePickerTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // The popup positions itself and watches outside clicks via JS interop;
        // loose mode makes all of it a no-op under bUnit.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<DatePicker> RenderPicker(
        BunitContext ctx,
        Action<ComponentParameterCollectionBuilder<DatePicker>>? configure = null) =>
        ctx.Render<DatePicker>(ps =>
        {
            ps.Add(p => p.Culture, CultureInfo.InvariantCulture);
            configure?.Invoke(ps);
        });

    [Fact]
    public void Toggle_HasDialogPopupSemantics_AndIsCollapsedByDefault()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx);

        var toggle = cut.Find("button.blaze-datepicker__toggle");
        Assert.Equal("dialog", toggle.GetAttribute("aria-haspopup"));
        Assert.Equal("false", toggle.GetAttribute("aria-expanded"));
        Assert.False(string.IsNullOrEmpty(toggle.GetAttribute("aria-label")));
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void PlaceholderDefaults_ToCultureShortDatePattern()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx);

        Assert.Equal(
            CultureInfo.InvariantCulture.DateTimeFormat.ShortDatePattern,
            cut.Find("input").GetAttribute("placeholder"));
    }

    [Fact]
    public void OpeningTheToggle_RendersDialog_RegistersPositioning_AndOutsideClickWatch()
    {
        using var ctx = CreateContext();
        var module = ctx.JSInterop.SetupModule("./_content/BlazeUI.Core/blazeui-core.js");
        var cut = RenderPicker(ctx);

        cut.Find("button.blaze-datepicker__toggle").Click();

        var dialog = cut.Find("[role=dialog]");
        Assert.Equal("false", dialog.GetAttribute("aria-modal"));
        Assert.Equal("true", cut.Find("button.blaze-datepicker__toggle").GetAttribute("aria-expanded"));
        Assert.Single(cut.FindAll("table[role=grid]"));

        module.VerifyInvoke("autoUpdatePosition");
        module.VerifyInvoke("onOutsideClick");
        // Focus moves into the calendar's focusable day on open.
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void ArrowDown_InInput_OpensThePopup()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx);

        cut.Find("input").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        Assert.Single(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void TypingAValidDate_ParsesAndBinds()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        cut.Find("input").Input("06/15/2024"); // invariant MM/dd/yyyy

        Assert.Equal(new DateOnly(2024, 6, 15), bound);
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void TypingAnOutOfRangeDate_IsRejected_SetsAriaInvalid_AndDoesNotBind()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var raised = false;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Min, new DateOnly(2024, 6, 1))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => { bound = v; raised = true; })));

        // Well-formed but before Min: same rejection the calendar grid applies.
        cut.Find("input").Input("05/15/2024");

        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.False(raised);
        Assert.Null(bound);
    }

    [Fact]
    public void TypingADisabledDate_IsRejected_SetsAriaInvalid_AndDoesNotBind()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var raised = false;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.DisabledDates, d => d == new DateOnly(2024, 6, 15))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => { bound = v; raised = true; })));

        cut.Find("input").Input("06/15/2024");

        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.False(raised);
        Assert.Null(bound);
    }

    [Fact]
    public void TypingAnInRangeDate_WithMinSet_CommitsTheValue()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Min, new DateOnly(2024, 6, 1))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        cut.Find("input").Input("06/15/2024");

        Assert.Equal(new DateOnly(2024, 6, 15), bound);
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void EmbeddedCalendar_InPopup_CanNavigateMonths_AndSelectNewMonthDay()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Value, new DateOnly(2024, 6, 10))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        cut.Find("button.blaze-datepicker__toggle").Click(); // open on June 2024
        Assert.Contains("June", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);

        cut.Find("button[aria-label='Next month']").Click(); // -> July 2024

        // The popup calendar's grid rebuilt to July (31 in-month day buttons).
        Assert.Contains("July", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(31, cut.FindAll("button.blaze-calendar__day").Count);

        // And a July day is selectable through the picker.
        cut.FindAll("button.blaze-calendar__day").First(b => b.TextContent.Trim() == "22").Click();
        Assert.Equal(new DateOnly(2024, 7, 22), bound);
    }

    [Fact]
    public void TypingInvalidText_SetsAriaInvalid_WithoutThrowing()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        cut.Find("input").Input("not a date");

        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Null(bound);
    }

    [Fact]
    public void SelectingADay_FillsInput_ClosesPopup_AndRaisesValueChanged()
    {
        using var ctx = CreateContext();
        DateOnly? bound = null;
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Value, new DateOnly(2024, 6, 10))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        cut.Find("button.blaze-datepicker__toggle").Click(); // open on June 2024
        cut.FindAll("button.blaze-calendar__day").First(b => b.TextContent.Trim() == "20").Click();

        Assert.Equal(new DateOnly(2024, 6, 20), bound);
        Assert.Equal("06/20/2024", cut.Find("input").GetAttribute("value"));
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Escape_ClosesThePopup()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx);

        cut.Find("button.blaze-datepicker__toggle").Click();
        Assert.Single(cut.FindAll("[role=dialog]"));

        cut.Find("[role=dialog]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public async Task OutsidePointerDown_ClosesThePopup()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx);

        cut.Find("button.blaze-datepicker__toggle").Click();
        Assert.Single(cut.FindAll("[role=dialog]"));

        await ((IOutsideClickListener)cut.Instance).OnOutsidePointerDownAsync();
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void ClearButton_ClearsTheValue()
    {
        using var ctx = CreateContext();
        DateOnly? bound = new DateOnly(2024, 6, 10);
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Value, new DateOnly(2024, 6, 10))
            .Add(p => p.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => bound = v)));

        Assert.Equal("06/10/2024", cut.Find("input").GetAttribute("value"));

        cut.Find("button.blaze-datepicker__clear").Click();

        Assert.Null(bound);
        Assert.Equal(string.Empty, cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void CloseOnSelectFalse_KeepsPopupOpen_AfterSelecting()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx, ps => ps
            .Add(p => p.Value, new DateOnly(2024, 6, 10))
            .Add(p => p.CloseOnSelect, false));

        cut.Find("button.blaze-datepicker__toggle").Click();
        cut.FindAll("button.blaze-calendar__day").First(b => b.TextContent.Trim() == "20").Click();

        Assert.Single(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void Disabled_RendersDisabledInputAndToggle()
    {
        using var ctx = CreateContext();
        var cut = RenderPicker(ctx, ps => ps.Add(p => p.Disabled, true));

        Assert.True(cut.Find("input").HasAttribute("disabled"));
        Assert.True(cut.Find("button.blaze-datepicker__toggle").HasAttribute("disabled"));
        // No clear button while disabled.
        Assert.Empty(cut.FindAll("button.blaze-datepicker__clear"));
    }

    [Fact]
    public void FormField_SuppliesId_DescribedBy_Required_AndInvalid()
    {
        using var ctx = CreateContext();

        var cut = ctx.Render<FormField>(ps => ps
            .Add(f => f.Label, "Start")
            .Add(f => f.For, "start")
            .Add(f => f.Required, true)
            .Add(f => f.Error, "Pick a date")
            .AddChildContent<DatePicker>(dp => dp.Add(p => p.Culture, CultureInfo.InvariantCulture)));

        var input = cut.Find("input");
        Assert.Equal("start", input.GetAttribute("id"));
        Assert.Equal("true", input.GetAttribute("aria-required"));
        Assert.True(input.HasAttribute("required"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal("start-error", input.GetAttribute("aria-describedby"));
    }
}
