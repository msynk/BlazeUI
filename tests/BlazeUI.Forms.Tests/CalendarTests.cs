using System.Globalization;
using AngleSharp.Dom;
using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Calendar = BlazeUI.Components.Calendar;

namespace BlazeUI.Forms.Tests;

public sealed class CalendarTests
{
    private static readonly DateOnly June2024 = new(2024, 6, 1);

    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.Services.AddBlazeUICore();
        // Roving focus is applied via FocusAsync (JS interop); loose mode no-ops it.
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        return ctx;
    }

    private static IRenderedComponent<Calendar> RenderCalendar(
        BunitContext ctx,
        Action<ComponentParameterCollectionBuilder<Calendar>>? configure = null) =>
        ctx.Render<Calendar>(ps =>
        {
            ps.Add(c => c.Culture, CultureInfo.InvariantCulture);
            ps.Add(c => c.DisplayMonth, June2024);
            configure?.Invoke(ps);
        });

    private static IElement DayButton(IRenderedComponent<Calendar> cut, int day) =>
        cut.FindAll("button.blaze-calendar__day").First(b => b.TextContent.Trim() == day.ToString(CultureInfo.InvariantCulture));

    [Fact]
    public void RendersGrid_WithLabelledTable_And42Gridcells()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx);

        var grid = cut.Find("table[role=grid]");
        var labelId = cut.Find(".blaze-calendar__label").GetAttribute("id");
        Assert.Equal(labelId, grid.GetAttribute("aria-labelledby"));

        Assert.Equal(42, cut.FindAll("[role=gridcell]").Count);

        // Seven column headers carrying the abbreviated weekday (full name in abbr).
        var headers = cut.FindAll("th[scope=col]");
        Assert.Equal(7, headers.Count);
        Assert.Equal("Sunday", headers[0].GetAttribute("abbr")); // invariant week starts Sunday
        Assert.Contains("Sun", headers[0].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectedValue_CarriesAriaSelected()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        var selected = cut.FindAll("button.blaze-calendar__day[aria-selected=true]");
        var button = Assert.Single(selected);
        Assert.Equal("10", button.TextContent.Trim());
    }

    [Fact]
    public void Today_CarriesAriaCurrentDate()
    {
        using var ctx = CreateContext();
        // No DisplayMonth override: the grid centers on today's month.
        var cut = ctx.Render<Calendar>(ps => ps.Add(c => c.Culture, CultureInfo.InvariantCulture));

        var current = cut.FindAll("button[aria-current=date]");
        var button = Assert.Single(current);
        Assert.Equal(DateTime.Today.Day.ToString(CultureInfo.InvariantCulture), button.TextContent.Trim());
    }

    [Fact]
    public void RovingTabindex_ExactlyOneDayIsFocusable()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        var focusable = cut.FindAll("button.blaze-calendar__day[tabindex='0']");
        var button = Assert.Single(focusable);
        Assert.Equal("10", button.TextContent.Trim());
    }

    [Fact]
    public void ArrowRight_MovesRovingFocus_ToNextDay_AndFocusesIt()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("11", focusable.TextContent.Trim());
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void ArrowDown_MovesRovingFocus_ByOneWeek()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("17", focusable.TextContent.Trim());
    }

    [Fact]
    public void DisabledDates_AreAriaDisabled_AndNotSelectable()
    {
        using var ctx = CreateContext();
        DateOnly? selected = null;
        var cut = RenderCalendar(ctx, ps => ps
            .Add(c => c.DisabledDates, d => d.Day == 15)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => selected = v)));

        var button = DayButton(cut, 15);
        Assert.Equal("true", button.GetAttribute("aria-disabled"));

        button.Click();
        Assert.Null(selected);
    }

    [Fact]
    public void OutOfRangeDays_AreAriaDisabled()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Min, new DateOnly(2024, 6, 10)));

        Assert.Equal("true", DayButton(cut, 5).GetAttribute("aria-disabled"));
        Assert.Null(DayButton(cut, 20).GetAttribute("aria-disabled"));
    }

    // Counts the number of days actually rendered as selectable buttons for the
    // displayed month (adjacent-month days render as spans, not buttons).
    private static int InMonthDayButtonCount(IRenderedComponent<Calendar> cut)
        => cut.FindAll("button.blaze-calendar__day").Count;

    [Fact]
    public void NextMonthButton_RebuildsGrid_ToTheNewMonthsDays()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx);

        Assert.Contains("June", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        // June 2024 has 30 days.
        Assert.Equal(30, InMonthDayButtonCount(cut));

        cut.Find("button[aria-label='Next month']").Click();

        // The grid must actually rebuild to July (31 days), not go blank/stale.
        Assert.Contains("July", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(31, InMonthDayButtonCount(cut));
        Assert.True(InMonthDayButtonCount(cut) > 0);

        // A known July day is present and exactly one day is in the tab order.
        Assert.Equal("31", DayButton(cut, 31).TextContent.Trim());
        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("1", focusable.TextContent.Trim()); // roving target re-clamped into July

        cut.Find("button[aria-label='Previous month']").Click();
        cut.Find("button[aria-label='Previous month']").Click();
        Assert.Contains("May", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(31, InMonthDayButtonCount(cut)); // May has 31 days
    }

    [Fact]
    public void NextMonth_ThenSelectingANewMonthDay_RaisesValueChanged()
    {
        using var ctx = CreateContext();
        DateOnly? selected = null;
        var cut = RenderCalendar(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => selected = v)));

        cut.Find("button[aria-label='Next month']").Click(); // -> July 2024

        // A day of the freshly-rendered month is selectable.
        DayButton(cut, 15).Click();
        Assert.Equal(new DateOnly(2024, 7, 15), selected);
    }

    [Fact]
    public void PageDown_AdvancesGridByOneMonth_AndMovesFocus()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "PageDown" });

        // Focus moved a month forward to July 10; the grid rebuilt to July (31 days).
        Assert.Contains("July", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(31, InMonthDayButtonCount(cut));
        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("10", focusable.TextContent.Trim());
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void ShiftPageDown_AdvancesGridByOneYear_AndMovesFocus()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "PageDown", ShiftKey = true });

        // June 2025: grid rebuilt to the new year's month, focus on June 10 2025.
        Assert.Contains("2025", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Contains("June", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(30, InMonthDayButtonCount(cut));
        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("10", focusable.TextContent.Trim());
    }

    [Fact]
    public void ArrowKey_CrossingMonthEdge_RebuildsGrid_AndFocusesTheDayInTheNewMonth()
    {
        using var ctx = CreateContext();
        // Focus on June 30 2024 (last day). ArrowRight rolls into July 1.
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 30)));

        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        // The grid crossed into July and the roving target is July 1.
        Assert.Contains("July", cut.Find(".blaze-calendar__label").TextContent, StringComparison.Ordinal);
        Assert.Equal(31, InMonthDayButtonCount(cut));
        var focusable = Assert.Single(cut.FindAll("button.blaze-calendar__day[tabindex='0']"));
        Assert.Equal("1", focusable.TextContent.Trim());
        // The newly-rendered target day actually receives DOM focus.
        ctx.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Fact]
    public void UncontrolledValue_ClickingADay_PersistsSelection_AcrossParentRerender()
    {
        using var ctx = CreateContext();
        // Value supplied WITHOUT ValueChanged (one-way / uncontrolled use).
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        DayButton(cut, 20).Click();

        // Selection moved to the clicked day.
        var selected = Assert.Single(cut.FindAll("button.blaze-calendar__day[aria-selected=true]"));
        Assert.Equal("20", selected.TextContent.Trim());

        // A parent re-render with the SAME fixed Value must not silently revert the
        // internal selection back to day 10.
        cut.Render(ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        selected = Assert.Single(cut.FindAll("button.blaze-calendar__day[aria-selected=true]"));
        Assert.Equal("20", selected.TextContent.Trim());
    }

    [Fact]
    public void ControlledValue_ExternalChange_UpdatesSelection()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 10)));

        // The parent genuinely changes Value: selection follows it (source of truth).
        cut.Render(ps => ps.Add(c => c.Value, new DateOnly(2024, 6, 25)));

        var selected = Assert.Single(cut.FindAll("button.blaze-calendar__day[aria-selected=true]"));
        Assert.Equal("25", selected.TextContent.Trim());
    }

    [Fact]
    public void Enter_SelectsFocusedDay_AndRaisesValueChanged()
    {
        using var ctx = CreateContext();
        DateOnly? selected = null;
        var cut = RenderCalendar(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => selected = v)));

        // No Value: focus starts on the first of the displayed month (June 1 2024).
        cut.Find("table[role=grid]").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        Assert.Equal(new DateOnly(2024, 6, 1), selected);
    }

    [Fact]
    public void ClickingADay_SelectsIt_AndRaisesValueChanged()
    {
        using var ctx = CreateContext();
        DateOnly? selected = null;
        var cut = RenderCalendar(ctx, ps => ps
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, v => selected = v)));

        DayButton(cut, 20).Click();

        Assert.Equal(new DateOnly(2024, 6, 20), selected);
    }

    [Fact]
    public void MondayFirstDayOfWeek_OrdersHeadersFromMonday()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.FirstDayOfWeek, DayOfWeek.Monday));

        var headers = cut.FindAll("th[scope=col]");
        Assert.Equal("Monday", headers[0].GetAttribute("abbr"));
        Assert.Equal("Sunday", headers[6].GetAttribute("abbr"));
    }

    [Fact]
    public void ShowAdjacentMonthsFalse_HidesAdjacentDays()
    {
        using var ctx = CreateContext();
        var cut = RenderCalendar(ctx, ps => ps.Add(c => c.ShowAdjacentMonths, false));

        // Adjacent (spilled) days are not rendered as dimmed spans.
        Assert.Empty(cut.FindAll("span.blaze-calendar__day.is-adjacent"));
        // But the grid still has its 42 gridcells (some now empty).
        Assert.Equal(42, cut.FindAll("[role=gridcell]").Count);
    }
}
