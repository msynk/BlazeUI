using BlazeUI.Forms;
using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class BlazeFieldArrayTests
{
    // Renders each row as a span carrying the row's stable id and its item text,
    // so tests can assert identity survives reordering/removal.
    private static RenderFragment<FieldArrayRow<string>> RowTemplate() =>
        row => builder =>
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "row-item");
            builder.AddAttribute(2, "data-id", row.Id.ToString());
            builder.AddContent(3, row.Item);
            builder.CloseElement();
        };

    private static IRenderedComponent<BlazeFieldArray<string>> Render(
        BunitContext ctx,
        IList<string> items,
        Action<IList<string>>? onChanged = null,
        int min = 0,
        int? max = null)
        => ctx.Render<BlazeFieldArray<string>>(ps => ps
            .Add(a => a.Items, items)
            .Add(a => a.ItemsChanged, EventCallback.Factory.Create<IList<string>>(
                ctx, v => onChanged?.Invoke(v)))
            .Add(a => a.MinItems, min)
            .Add(a => a.MaxItems, max)
            .Add(a => a.ItemFactory, (Func<string>)(() => "new"))
            .Add(a => a.ChildContent, RowTemplate()));

    [Fact]
    public void RendersOneRowPerItem_WithLabeledRemoveButtons()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, new List<string> { "a", "b", "c" });

        Assert.Equal(3, cut.FindAll(".blaze-field-array__row").Count);
        var removes = cut.FindAll(".blaze-field-array__remove");
        Assert.Equal("Remove item 1", removes[0].GetAttribute("aria-label"));
        Assert.Equal("Remove item 3", removes[2].GetAttribute("aria-label"));
    }

    [Fact]
    public async Task Add_AppendsFactoryItem_AndRaisesItemsChanged()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a" };
        IList<string>? changed = null;
        var cut = Render(ctx, items, v => changed = v);

        await cut.InvokeAsync(() => cut.Instance.Add());

        Assert.Equal(new[] { "a", "new" }, items);
        Assert.Same(items, changed);
        Assert.Equal(2, cut.FindAll(".blaze-field-array__row").Count);
    }

    [Fact]
    public void PerRowRemoveButton_RemovesThatRow()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "b", "c" };
        var cut = Render(ctx, items);

        cut.FindAll(".blaze-field-array__remove")[0].Click();

        Assert.Equal(new[] { "b", "c" }, items);
    }

    [Fact]
    public async Task Move_ReordersItems_AndKeepsStableIdentityWithEachItem()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "b", "c" };
        var cut = Render(ctx, items);

        // Capture the stable id assigned to item "b" before the move.
        string IdOf(string item) => cut.FindAll(".row-item")
            .Single(e => e.TextContent == item).GetAttribute("data-id")!;
        var idOfB = IdOf("b");

        await cut.InvokeAsync(() => cut.Instance.Move(1, 0)); // b -> front

        Assert.Equal(new[] { "b", "a", "c" }, items);
        // The id followed the item, proving state is keyed to identity not index.
        Assert.Equal(idOfB, IdOf("b"));
        Assert.Equal("b", cut.FindAll(".row-item")[0].TextContent);
    }

    [Fact]
    public async Task Swap_ExchangesTwoRows()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "b", "c" };
        var cut = Render(ctx, items);

        await cut.InvokeAsync(() => cut.Instance.Swap(0, 2));

        Assert.Equal(new[] { "c", "b", "a" }, items);
    }

    [Fact]
    public async Task Insert_PlacesItemAtIndex()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "c" };
        var cut = Render(ctx, items);

        await cut.InvokeAsync(() => cut.Instance.Insert(1, "b"));

        Assert.Equal(new[] { "a", "b", "c" }, items);
    }

    [Fact]
    public void MaxItems_DisablesAdd_AndShowsMessage()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, new List<string> { "a", "b" }, max: 2);

        Assert.True(cut.Find(".blaze-field-array button.blaze-btn").HasAttribute("disabled"));
        Assert.Contains("At most 2", cut.Find(".blaze-field-array__message").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void MinItems_DisablesRemove_AndShowsMessage()
    {
        using var ctx = new BunitContext();
        var cut = Render(ctx, new List<string> { "a", "b" }, min: 2);

        Assert.All(cut.FindAll(".blaze-field-array__remove"),
            b => Assert.True(b.HasAttribute("disabled")));
        Assert.Contains("At least 2", cut.Find(".blaze-field-array__message").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void MinItems_GatesTheRemoveMethod()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "b" };
        var cut = Render(ctx, items, min: 2);

        cut.FindAll(".blaze-field-array__remove")[0].Click(); // disabled: no-op

        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task Add_WithNullItems_UsesInternalList_AndSurvivesReRender()
    {
        using var ctx = new BunitContext();

        // Uncontrolled: no Items bound. The component must not write to its own
        // Items parameter; it keeps an internal working list instead.
        var cut = ctx.Render<BlazeFieldArray<string>>(ps => ps
            .Add(a => a.ItemFactory, (Func<string>)(() => "new"))
            .Add(a => a.ChildContent, RowTemplate()));

        await cut.InvokeAsync(() => cut.Instance.Add());
        Assert.Single(cut.FindAll(".blaze-field-array__row"));

        // A parent re-render (Items still null) must NOT clobber the added row: an
        // ``Items ??= new()`` on the parameter would be reset by the framework.
        cut.Render(ps => ps
            .Add(a => a.ItemFactory, (Func<string>)(() => "new"))
            .Add(a => a.ChildContent, RowTemplate()));

        Assert.Single(cut.FindAll(".blaze-field-array__row"));
        Assert.Equal("new", cut.Find(".row-item").TextContent);
    }

    [Fact]
    public void ExternalRemoveAt0_DoesNotBleedRemovedRowState_IntoSurvivor()
    {
        using var ctx = new BunitContext();
        var items = new List<string> { "a", "b" };
        var cut = Render(ctx, items);

        string IdAt(int i) => cut.FindAll(".row-item")[i].GetAttribute("data-id")!;
        var idOfRemovedRow = IdAt(0); // the id keyed to "a"'s row

        // Mutate the bound list OUT OF BAND (not through the component's methods),
        // then force a re-render as a consumer would.
        items.RemoveAt(0);
        cut.Render(ps => ps
            .Add(a => a.Items, items)
            .Add(a => a.ItemFactory, (Func<string>)(() => "new"))
            .Add(a => a.ChildContent, RowTemplate()));

        // Exactly one surviving row, showing the CORRECT data ("b").
        Assert.Single(cut.FindAll(".blaze-field-array__row"));
        Assert.Equal("b", cut.Find(".row-item").TextContent);

        // Ids were regenerated, so "b"'s row never inherits the removed "a" row's
        // @key/state (a trim-tail reconcile would have reused "a"'s id here).
        Assert.NotEqual(idOfRemovedRow, IdAt(0));
    }
}
