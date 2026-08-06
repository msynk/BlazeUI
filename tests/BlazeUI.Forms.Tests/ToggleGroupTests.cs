using BlazeUI.Components;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace BlazeUI.Forms.Tests;

// bUnit render/keyboard tests for ToggleGroup + ToggleGroupItem.
public sealed class ToggleGroupTests
{
    private static BunitContext CreateContext()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose; // roving-focus FocusAsync is a no-op in tests
        return ctx;
    }

    private static IRenderedComponent<ToggleGroup<string>> RenderSingle(
        BunitContext ctx, string selected, Action<string> onChange, bool disabled = false) =>
        ctx.Render<ToggleGroup<string>>(ps => ps
            .Add(g => g.Value, selected)
            .Add(g => g.Disabled, disabled)
            .Add(g => g.ValueChanged, EventCallback.Factory.Create<string?>(ctx, v => onChange(v!)))
            .AddChildContent<ToggleGroupItem<string>>(i => i.Add(x => x.Value, "list").AddChildContent("List"))
            .AddChildContent<ToggleGroupItem<string>>(i => i.Add(x => x.Value, "board").AddChildContent("Board"))
            .AddChildContent<ToggleGroupItem<string>>(i => i.Add(x => x.Value, "cal").AddChildContent("Cal")));

    [Fact]
    public void SingleSelect_IsRadiogroup_WithRadioItems()
    {
        using var ctx = CreateContext();
        var cut = RenderSingle(ctx, "board", _ => { });

        Assert.Equal("radiogroup", cut.Find(".blaze-toggle-group").GetAttribute("role"));

        var items = cut.FindAll(".blaze-toggle-group__item");
        Assert.Equal(3, items.Count);
        Assert.All(items, i => Assert.Equal("radio", i.GetAttribute("role")));

        // "board" is selected.
        Assert.Equal("true", items[1].GetAttribute("aria-checked"));
        Assert.Equal("false", items[0].GetAttribute("aria-checked"));
        Assert.Contains("is-selected", items[1].GetAttribute("class"), StringComparison.Ordinal);
    }

    [Fact]
    public void SingleSelect_RovingTabindex_OnlySelectedIsTabStop()
    {
        using var ctx = CreateContext();
        var cut = RenderSingle(ctx, "board", _ => { });

        var items = cut.FindAll(".blaze-toggle-group__item");
        Assert.Equal("-1", items[0].GetAttribute("tabindex"));
        Assert.Equal("0", items[1].GetAttribute("tabindex"));
        Assert.Equal("-1", items[2].GetAttribute("tabindex"));
    }

    [Fact]
    public void SingleSelect_Click_SelectsItem()
    {
        using var ctx = CreateContext();
        string? selected = "board";
        var cut = RenderSingle(ctx, "board", v => selected = v);

        cut.FindAll(".blaze-toggle-group__item")[2].Click();

        Assert.Equal("cal", selected);
    }

    [Fact]
    public void SingleSelect_ArrowRight_MovesSelection()
    {
        using var ctx = CreateContext();
        string? selected = "board";
        var cut = RenderSingle(ctx, "board", v => selected = v);

        cut.Find("[role=radiogroup]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal("cal", selected);
    }

    [Fact]
    public void SingleSelect_Home_SelectsFirst()
    {
        using var ctx = CreateContext();
        string? selected = "board";
        var cut = RenderSingle(ctx, "board", v => selected = v);

        cut.Find("[role=radiogroup]").KeyDown(new KeyboardEventArgs { Key = "Home" });

        Assert.Equal("list", selected);
    }

    [Fact]
    public void MultiSelect_IsGroup_WithPressedButtons_AndTogglesValues()
    {
        using var ctx = CreateContext();
        IReadOnlyCollection<string> values = ["bold"];

        var cut = ctx.Render<ToggleGroup<string>>(ps => ps
            .Add(g => g.Multiple, true)
            .Add(g => g.Values, values)
            .Add(g => g.ValuesChanged, EventCallback.Factory.Create<IReadOnlyCollection<string>?>(ctx, v => values = v ?? []))
            .AddChildContent<ToggleGroupItem<string>>(i => i.Add(x => x.Value, "bold").AddChildContent("Bold"))
            .AddChildContent<ToggleGroupItem<string>>(i => i.Add(x => x.Value, "italic").AddChildContent("Italic")));

        Assert.Equal("group", cut.Find(".blaze-toggle-group").GetAttribute("role"));

        var items = cut.FindAll(".blaze-toggle-group__item");
        Assert.All(items, i => Assert.False(i.HasAttribute("role"))); // native button role
        Assert.Equal("true", items[0].GetAttribute("aria-pressed"));
        Assert.Equal("false", items[1].GetAttribute("aria-pressed"));

        // Toggle italic on.
        items[1].Click();
        Assert.Contains("italic", values);
        Assert.Contains("bold", values);

        // Toggle bold off.
        cut.FindAll(".blaze-toggle-group__item")[0].Click();
        Assert.DoesNotContain("bold", values);
    }

    [Fact]
    public void Disabled_Group_DisablesEveryItem()
    {
        using var ctx = CreateContext();
        var cut = RenderSingle(ctx, "board", _ => { }, disabled: true);

        Assert.All(cut.FindAll(".blaze-toggle-group__item"), i => Assert.True(i.HasAttribute("disabled")));
    }
}
